// SpaceWorld: the world of the two space tiers (T4 solar system, T5 cosmos). A TierWorld subclass (tierDef.createWorld returns one) that replaces the terrain / water / stock sky with
//   * ONE ground disc (circle mesh + painted macro texture, unlit) instead of ~60 terrain tiles; no height grid (heightAt = 1 inside the playable disc, -60 outside)
//   * a procedural space sky (stars, Milky-Way band, nebula tint, optional sun halo) that keeps the uniforms the engine pokes (uTime, uBelow) so setFarClip / setLateSky / env map still work
//   * a "headlamp" key light that follows the camera (planets and the hero are always readable) + an optional coloured rim light, no shadows (nothing receives one on an unlit plane)
//   * camera-following decor on world.group (freed by the engine's group traversal): star-point shells at different follow factors (parallax), three scales of dust motes (speed read at any size),
//     glow halos (the Sun's corona, the Universe's aura), background galaxy sprites (one instanced draw call)
// Configuration lives in tierDef.world.space (see t4_world.js / t5_world.js). Everything here is browser-only EXCEPT the class definition itself (node tools only build a plain TierWorld).
import * as THREE from 'three';
import { TierWorld } from '../tierworld.js';
import { KINDS } from '../kinds.js';
import { RNG, clamp, lerp, smoothstep, TAU } from '../util.js';
import { mkCanvas } from './kit.js';
import { noise3, N3_GLSL, n4c, fbc } from './noise3.js';
import { SPU, gasMat, GS, spaceLevel } from './spacemat.js';

// ---------------------------------------------------------------------------------------------------------------------------------------------
// sky
// ---------------------------------------------------------------------------------------------------------------------------------------------
const SKY_VERT = `varying vec3 vDir; void main(){ vDir = normalize(position); vec4 p = modelViewMatrix*vec4(position,1.); gl_Position = projectionMatrix*p; gl_Position.z = gl_Position.w; }`;
const SKY_FRAG = `
varying vec3 vDir; uniform vec3 uTop,uHor,uGround,uFogCol,uBandN,uBandCol,uNebA,uNebB,uSunDir,uSunCol; uniform float uTime,uBelow,uBandAmt,uNebAmt,uStars,uSunAmt,uFade,uGlowK; uniform samplerCube uGlow,uGlowB;
float h13(vec3 p){ p=fract(p*.1031); p+=dot(p,p.zyx+31.32); return fract((p.x+p.y)*p.z); }
vec3 h33(vec3 p){ p=fract(p*vec3(.1031,.1030,.0973)); p+=dot(p,p.yxz+33.33); return fract((p.xxy+p.yxx)*p.zyx); }
// a few bright stars and very many faint ones: brightness falls off steeply, colours are those of black bodies, no flicker (there is no air here)
vec3 stars(vec3 d,float sc,float thr,float sz){
  vec3 p=d*sc, id=floor(p); float r=h13(id); if(r<thr) return vec3(0.); vec3 f=p-id-.5, h=h33(id+1.7), o=(h-.5)*.7;
  float px=length(fwidth(d))*sc, s=max(sz,px*.85), dd=length(f-o), b=(1.-smoothstep(0.,s,dd))*(sz/s);
  float m=fract(r*91.7), mag=.10+.35*m*m+3.2*pow(m,14.); vec3 c=mix(mix(vec3(1.,.62,.36),vec3(1.,.93,.84),smoothstep(0.,.45,h.x)),vec3(.62,.76,1.),smoothstep(.55,1.,h.x));
  return c*b*mag;
}
void main(){
  vec3 d=normalize(vDir); float h=d.y; vec3 col=mix(uTop,uHor,exp(-abs(h)*5.));
  // the glow of the Milky Way and the far nebulae is baked once into a small cube (bakeGlow); a: how thick the stars stand there
  vec4 g=textureCube(uGlow,d); if(uGlowK>.002) g=mix(g,textureCube(uGlowB,d),uGlowK); col+=g.rgb;
  vec3 st=stars(d,120.,.82,.055)*(.75+1.0*g.a);   /* the few bright ones are the star points (buildDecor shells) */ 
#ifdef FINE
  if(g.a>.25) st+=stars(d,350.,.60,.065)*(g.a-.25)*1.6;
#endif
  col+=st*uStars*1.7;
  float s=max(dot(d,uSunDir),0.); col+=uSunCol*uSunAmt*(pow(s,8.)*.018+pow(s,60.)*.07+pow(s,700.)*.5);
  gl_FragColor=vec4(col,uFade);
}`;
/** generator: the soft light of a space sky (a grainy river with dark lanes of dust, faint nebulae) into a small half-float cube. On the CPU, in slices: no shader to compile, no fragment work per frame */
function* bakeGlow(U, N) {
  const im = [], n = U.uBandN.value, bc = U.uBandCol.value, na = U.uNebA.value, nb = U.uNebB.value, ba = U.uBandAmt.value, ne = U.uNebAmt.value, sm = smoothstep, ns = 3 + n.x * 5, H = THREE.DataUtils.toHalfFloat; let cx = n.y * 1 - n.z * 0.1, cy = n.z * 0.35 - n.x * 1, cz = n.x * 0.1 - n.y * 0.35; const cl0 = 1 / Math.hypot(cx, cy, cz); cx *= cl0; cy *= cl0; cz *= cl0;
  for (let f = 0; f < 6; f++) {
    const a = new Uint16Array(N * N * 4); for (let j = 0; j < N; j++) {
      for (let i = 0; i < N; i++) {
        const u = 2 * (i + 0.5) / N - 1, v = 2 * (j + 0.5) / N - 1; let x, y, z; if (f === 0) { x = 1; y = -v; z = -u; } else if (f === 1) { x = -1; y = -v; z = u; } else if (f === 2) { x = u; y = 1; z = v; } else if (f === 3) { x = u; y = -1; z = -v; } else if (f === 4) { x = u; y = -v; z = 1; } else { x = -u; y = -v; z = -1; }
        const l = 1 / Math.hypot(x, y, z); x *= l; y *= l; z *= l; const bd = x * n.x + y * n.y + z * n.z, mid = sm(-0.2, 1, x * cx + y * cy + z * cz), band = Math.exp(-bd * bd * lerp(70, 26, mid * mid)) * (0.35 + 1.15 * mid * mid); let r = 0, g = 0, b = 0, al = 0;
        if (band > 0.01 && ba > 0) { const wx = x * 3.1 + 0.55 * (n4c(x * 2.3, y * 2.3, z * 2.3, 0) - 0.5), wy = y * 3.1 + 0.55 * (n4c(x * 2.3, y * 2.3, z * 2.3, 1) - 0.5), wz = z * 3.1 + 0.55 * (n4c(x * 2.3, y * 2.3, z * 2.3, 2) - 0.5), cl = fbc(wx * 3.6, wy * 3.6, wz * 3.6), dn = fbc(wx * 5.2 + 4, wy * 5.2 + 4, wz * 5.2 + 4);
          const ln = sm(0.52, 0.74, dn + 0.2 * Math.exp(-bd * bd * 160) - 0.04) * Math.exp(-bd * bd * 42), k = ba * band * (0.26 + 0.34 * cl) * (1 - 0.5 * ln) * 0.55, q = mid * 0.6; r = lerp(bc.r, 1, q) * k; g = lerp(bc.g, 0.8, q) * k; b = lerp(bc.b, 0.58, q) * k; al = band * (1 - 0.6 * ln) * (0.5 + 1.1 * cl); }
        if (ne > 0.001) { const w = sm(0.5, 0.74, fbc(x * 1.7 + ns, y * 1.7 + 1, z * 1.7 + 7)); if (w > 0) {   // a nebula: a few regions of the sky, folded veils with bright threads, cut by lanes of dust, hot in the middle and cold at the rim
          const ux = x * 4 + 1.5 * (n4c(x * 3.1, y * 3.1, z * 3.1, 0) - 0.5), uy = y * 4 + 1.5 * (n4c(x * 3.1, y * 3.1, z * 3.1, 1) - 0.5), uz = z * 4 + 1.5 * (n4c(x * 3.1, y * 3.1, z * 3.1, 2) - 0.5), veil = fbc(ux * 1.3, uy * 1.3, uz * 1.3), rd = 1 - Math.abs(2 * fbc(ux * 2.1 + 5, uy * 2.1, uz * 2.1 + 3) - 1), th = Math.pow(rd, 9), du = sm(0.47, 0.6, fbc(ux * 1.7 + 9, uy * 1.7 + 2, uz * 1.7));
          const k = ne * w * (0.10 + 1.5 * veil * veil + 1.3 * th * w) * (1 - 0.85 * du) * 0.8, t = sm(0.2, 0.85, w + 0.5 * (veil - 0.5)); r += lerp(nb.r, na.r, t) * k; g += lerp(nb.g, na.g, t) * k; b += lerp(nb.b, na.b, t) * k; } }
        const o = (j * N + i) * 4; a[o] = H(r); a[o + 1] = H(g); a[o + 2] = H(b); a[o + 3] = H(al);
      }
      if ((j & 7) === 7) yield;
    }
    const t = new THREE.DataTexture(a, N, N, THREE.RGBAFormat, THREE.HalfFloatType); t.needsUpdate = true; im.push(t);
  }
  const c = new THREE.CubeTexture(im); c.format = THREE.RGBAFormat; c.type = THREE.HalfFloatType; c.minFilter = c.magFilter = THREE.LinearFilter; c.generateMipmaps = false; c.needsUpdate = true; return c;
}

/** the corona of a star: streamers round a disc of radius r (share of the card's half size) */
export function coronaMat(r) {
  return new THREE.ShaderMaterial({ name: 'corona', uniforms: { uA: { value: 1 }, uTime: SPU.uTime, uN3: { value: noise3() }, uR: { value: r } }, vertexShader: 'varying vec2 vQ; void main(){ vQ=position.xy*2.; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }',
          fragmentShader: `varying vec2 vQ; uniform float uA,uTime,uR; ${N3_GLSL} void main(){ float r=length(vQ)/uR, e=length(vQ); if(e>1.) discard; vec2 a=vQ/max(e,1e-4); float x=max(r-1.,0.); vec4 A=n4(vec3(a*2.6,uTime*.010+x*.10)), B=n4(vec3(a*8.5,uTime*.02+x*.25)); float st=.62*A.r+.38*B.r, fi=B.g, lo=B.b, pr=smoothstep(.70,.88,B.a)*smoothstep(.16,.0,abs(x-.07-.05*lo));
 float k=exp(-x*2.1)*(.30+1.5*pow(st*1.55,3.)) *(.55+.9*fi) + exp(-x*13.)*1.3 + .05/(.35+x*x*1.8); k*=1.-smoothstep(.55,1.,e); vec3 c=mix(vec3(1.,.80,.56),vec3(1.,.50,.20),clamp(x*.55,0.,1.)); gl_FragColor=vec4((c*k*1.15+vec3(1.,.26,.10)*pr*2.2)*uA,1.); }`,
          transparent: true, depthWrite: false, blending: THREE.AdditiveBlending });
}
/** soft radial glow texture: stops = [[t, 'rgba(...)'], ...] (t 0 centre .. 1 edge) */
export function radialTexture(size, stops) {
  const c = mkCanvas(size, size), g = c.getContext('2d'), h = size / 2, gr = g.createRadialGradient(h, h, 0, h, h, h);
  for (const [t, col] of stops) gr.addColorStop(t, col);
  g.fillStyle = gr; g.fillRect(0, 0, size, size);
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; tex.anisotropy = 1; return tex;
}
/** star-burst (rays) texture: n rays of varying length fading out */
export function raysTexture(size, n, col = '255,240,210') {
  const c = mkCanvas(size, size), g = c.getContext('2d'), h = size / 2; g.translate(h, h); const rng = new RNG(4411);
  for (let i = 0; i < n; i++) {
    const a = (i / n) * TAU + rng.range(-0.05, 0.05), L = h * rng.range(0.5, 1.0), w = size * rng.range(0.008, 0.02);
    const gr = g.createLinearGradient(0, 0, Math.cos(a) * L, Math.sin(a) * L); gr.addColorStop(0, `rgba(${col},0.55)`); gr.addColorStop(1, `rgba(${col},0)`);
    g.strokeStyle = gr; g.lineWidth = w; g.lineCap = 'round'; g.beginPath(); g.moveTo(0, 0); g.lineTo(Math.cos(a) * L, Math.sin(a) * L); g.stroke();
  }
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; return tex;
}
/** the floor of a space world ends in a soft rim (alpha, written in the opaque pass) and can be faded as a whole (material.opacity): the floor of the next, bigger world shows through / around it */
function softFloor(mat, uv) {
  
  mat.blending = THREE.CustomBlending; mat.blendSrc = THREE.SrcAlphaFactor; mat.blendDst = THREE.OneMinusSrcAlphaFactor; mat.transparent = false;
  mat.onBeforeCompile = (sh) => {   /* (the tiled detail of the land floors is not worth its two texture reads on a sheet of dust) */
    sh.fragmentShader = sh.fragmentShader.replace('#include <map_fragment>', '#include <map_fragment>\n{ float dmR = 2.0 * length( vMapUv - 0.5 ); diffuseColor.a *= ( 1.0 - smoothstep( 0.82, 0.995, dmR ) ) * clamp( max( diffuseColor.r, max( diffuseColor.g, diffuseColor.b ) ) * 7.0, 0.0, 0.94 ); }');   /* a thin sheet of dust, not a floor: where there is none the stars below show */
  };
  mat.customProgramCacheKey = () => 'dm-floor-3';
}

/** soft round point sprite (shared by the star shells and the dust motes) */
export function dotTexture() {
  const c = mkCanvas(64, 64), g = c.getContext('2d'), gr = g.createRadialGradient(32, 32, 0, 32, 32, 32);
  gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.25, 'rgba(255,255,255,0.75)'); gr.addColorStop(0.6, 'rgba(255,255,255,0.18)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(0, 0, 64, 64);
  const tex = new THREE.CanvasTexture(c); tex.colorSpace = THREE.SRGBColorSpace; return tex;
}
const _fw = new THREE.Vector3(), _col = new THREE.Color();

// ---------------------------------------------------------------------------------------------------------------------------------------------
export class SpaceWorld extends TierWorld {
  constructor(seed, def, opts = {}) {
    super(seed, def, opts); this.fine = (opts.level ?? 2) > 1; if (typeof document !== 'undefined') spaceLevel(this.fine ? 2 : 1); this.sp = this.cfg.space || {};
    this._e2 = this.E * this.E; this.follow = []; this.layers = []; this.halos = []; this.extraTex = []; this.lowEnd = !!opts.lowRes; this.fogMul = this.sp.fogMul ?? 0.3;
  }
  // flat plane: everything stands at y = 1 inside the playable disc, void outside (nothing is ever eaten out there)
  heightAt(x, z) {
    const h = this.home; if (h && h.on) { const dx = x - h.x, dz = z - h.z, d2 = dx * dx + dz * dz; if (d2 < h.r2) return h.cy + Math.sqrt(h.R * h.R - d2) - h.sink; }   // the planet the hero grew up on: a ball to stand on (and step off)
    return x * x + z * z < this._e2 ? 1.0 : -60;
  }
  slopeAt() { return 0; }
  rawHeight() { return 1.0; }
  *buildHeightsGen() { this.hg = new Float32Array(4); this.prog = 1; yield; }

  // ---------- visuals ----------
  *buildGen(scene, renderer) {
    const mood = this.mood, S = this.sp; this.scene = scene; const group = (this.group = new THREE.Group()); scene.add(group);
    this.hemi = new THREE.HemisphereLight(mood.hemiSky, mood.hemiGround, mood.hemiI); group.add(this.hemi);
    const sun = (this.sun = new THREE.DirectionalLight(mood.sunColor, mood.sunI)); sun.castShadow = false; group.add(sun); group.add(sun.target);
    this.sunDir = new THREE.Vector3(0.4, 0.7, 0.5).normalize(); this.keyElev = ((S.key && S.key.elev) ?? 40) * Math.PI / 180; this.keySide = (S.key && S.key.side) ?? 0.55;
    if (S.rim) { const r = (this.rim = new THREE.DirectionalLight(S.rim.color, S.rim.i)); r.castShadow = false; group.add(r); group.add(r.target); this.rimElev = (S.rim.elev ?? 18) * Math.PI / 180; this.rimSide = S.rim.side ?? -0.5; }
    scene.fog = new THREE.FogExp2(mood.fog, 0.0008);
    // sky
    const K = S.sky || {}, V = (h, d) => new THREE.Color(h ?? d), bn = new THREE.Vector3(...(K.band || [0.25, 0.82, 0.5])).normalize();
    this.skyMat = new THREE.ShaderMaterial({
      uniforms: {
        uTop: { value: new THREE.Color(mood.skyTop) }, uHor: { value: new THREE.Color(mood.skyHor) }, uGround: { value: new THREE.Color(mood.skyGround) }, uFogCol: { value: new THREE.Color(mood.fog) }, uTime: { value: 0 }, uBelow: { value: 0 },
        uBandN: { value: bn }, uBandCol: { value: V(K.bandCol, 0x6a5a90) }, uBandAmt: { value: (K.bandAmt ?? 0.3) * (this.fine ? 1 : 0.45) /* without its fine stars the band would be smoke */ }, uNebA: { value: V(K.nebA, 0x401a6a) }, uNebB: { value: V(K.nebB, 0x104a6a) }, uNebAmt: { value: K.nebAmt ?? 0.25 },
        uStars: { value: K.stars ?? 1 }, uSunDir: { value: new THREE.Vector3(0, 1, 0) }, uSunCol: { value: V(K.sunCol, 0xffe0a0) }, uSunAmt: { value: K.sunAmt ?? 0 }, uFade: { value: 1 }, uGlow: { value: null }, uGlowB: { value: null }, uGlowK: { value: 0 },
      },
      defines: this.fine ? { FINE: 1 } : {}, vertexShader: SKY_VERT, fragmentShader: SKY_FRAG, side: THREE.BackSide, depthWrite: false, depthTest: false, fog: false,
      blending: THREE.CustomBlending, blendSrc: THREE.SrcAlphaFactor, blendDst: THREE.OneMinusSrcAlphaFactor,   // stays in the opaque list; uFade < 1 only while it is laid over the previous world's sky
    });
    this.sky = new THREE.Mesh(new THREE.SphereGeometry(10000, 32, 16), this.skyMat); this.sky.renderOrder = -10; this.sky.frustumCulled = false; group.add(this.sky);
    { const U = this.skyMat.uniforms; U.uGlow.value = U.uGlowB.value = yield* bakeGlow(U, this.lowEnd ? 96 : 224); }
    yield; this.buildEnv(renderer); yield;
    yield* this.buildTerrainGen(group); yield;
    this.buildDecor(group); yield;
  }
  *buildTerrainGen(group) {
    yield* this.paintMacro();
    const E = this.E, g = new THREE.CircleGeometry(E, 96); g.rotateX(-Math.PI / 2); g.translate(0, 1.0, 0);
    const pa = g.attributes.position, uv = g.attributes.uv, n = pa.count, col = new Float32Array(n * 3).fill(1); for (let i = 0; i < n; i++) uv.setXY(i, (pa.getX(i) + E) / (2 * E), (pa.getZ(i) + E) / (2 * E));
    g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 1, 0), E * 1.01);
    this.terrainMat = this.makeTerrainMat(); const mesh = new THREE.Mesh(g, this.terrainMat); mesh.frustumCulled = false; mesh.name = 'ground'; group.add(mesh);
    softFloor(this.terrainMat, uv); this.terrainMat.depthWrite = false; mesh.renderOrder = -7; this.floor = mesh;
    this.terrainMeshes = [mesh]; this.terrainTiles = []; this.lodOn = false; this.lodNear = 100; this.prog = 0.8; yield;
  }
  *buildWaterGen() { this.waterMat = null; }
  // gentle fog: the playable disc must stay readable to its rim (the engine's fogFar, used for the mobile far clip / entity cull, is kept)
  setFog(density) { this.scene.fog.density = density * this.fogMul; this.fogFar = 2.4 / density; }

  buildDecor(group) {
    const S = this.sp, rng = new RNG(this.seed0 * 17 + 3), low = this.lowEnd, dotTex = dotTexture(); this.extraTex.push(dotTex);
    // ---- star shells (parallax): sprite-free Points, additive, depth tested (drawn after the opaque pass: geometry in front hides them) ----
    for (const sh of S.shells || []) {
      const n = low ? Math.ceil(sh.n * 0.6) : sh.n, pos = new Float32Array(n * 3), col = new Float32Array(n * 3), cols = (sh.cols || [0xffffff, 0xaaccff, 0xffddaa]).map((h) => new THREE.Color(h));
      for (let i = 0; i < n; i++) {
        const v = rng.range(-0.25, 1), th = rng.range(0, TAU), rr = Math.sqrt(Math.max(0, 1 - v * v)), r = sh.r * rng.range(0.92, 1.0), b = rng.range(0.35, 1) * (sh.bright ?? 1), c = cols[i % cols.length];
        pos[i * 3] = Math.cos(th) * rr * r; pos[i * 3 + 1] = v * r; pos[i * 3 + 2] = Math.sin(th) * rr * r; col[i * 3] = c.r * b; col[i * 3 + 1] = c.g * b; col[i * 3 + 2] = c.b * b;
      }
      const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), sh.r * 1.1);
      const m = new THREE.PointsMaterial({ size: sh.size, map: dotTex, sizeAttenuation: false, vertexColors: true, transparent: true, depthWrite: false, fog: false, blending: THREE.AdditiveBlending });
      const p = new THREE.Points(g, m); p.frustumCulled = false; p.renderOrder = -4; group.add(p); this.follow.push({ obj: p, k: sh.k ?? 1 });
    }
    // ---- dust motes: three world-fixed lattices (cube half sizes B), re-centred on the hero each frame; each layer fades in/out with the hero radius (speed read at every scale) ----
    const D = S.dust; if (D) {
      const defs = D.layers || [[14, 0.07, 0, 0, 3.2, 5.5], [52, 0.3, 1.6, 3.2, 9, 15], [190, 1.3, 7.5, 12, 40, 60]];   // [B, size, R fade-in start, full, R fade-out start, gone]
      for (const [B, size, a0, a1, b0, b1] of defs) {
        const n = low ? Math.ceil(D.n * 0.6) : D.n, off = new Float32Array(n * 3), pos = new Float32Array(n * 3), col = new Float32Array(n * 3), base = new Float32Array(n), c0 = new THREE.Color(D.col ?? 0xbcd4ff), c1 = new THREE.Color(D.col2 ?? 0xffe2b8);
        for (let i = 0; i < n; i++) { off[i * 3] = rng.next(); off[i * 3 + 1] = rng.next(); off[i * 3 + 2] = rng.next(); base[i] = rng.range(0.3, 1); _col.copy(c0).lerp(c1, rng.next() < 0.3 ? 1 : 0); col[i * 3] = _col.r; col[i * 3 + 1] = _col.g; col[i * 3 + 2] = _col.b; }
        const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.BufferAttribute(pos, 3)); g.setAttribute('color', new THREE.BufferAttribute(col, 3)); g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e6);
        const m = new THREE.PointsMaterial({ size, map: dotTex, sizeAttenuation: true, vertexColors: true, transparent: true, opacity: 0, depthWrite: false, fog: false, blending: THREE.AdditiveBlending });
        const p = new THREE.Points(g, m); p.frustumCulled = false; p.visible = false; p.renderOrder = 3; group.add(p);
        this.layers.push({ p, m, B, off, pos, col, base, col0: new Float32Array(col), n, a0, a1, b0, b1, gain: D.gain ?? 1, hmax: D.h ?? 0.7 });
      }
    }
    // ---- glow halos (camera facing quads, additive): the Sun's corona etc. ----
    for (const h of S.halos || []) {
      if (h.corona) {   // the Sun's corona: streamers of the noise field round the disc, brighter close in; one card, no texture
        const mat = coronaMat(h.corona / (h.size * 0.5));
        const mesh = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), mat); mesh.scale.set(h.size, h.size, 1); mesh.position.set(h.x ?? 0, h.y ?? 0, h.z ?? 0); mesh.frustumCulled = false; mesh.renderOrder = 4; group.add(mesh); this.halos.push({ mesh, mat, cfg: h, rays: null }); continue;
      }
      const tex = radialTexture(256, h.stops || [[0, 'rgba(255,236,190,1)'], [0.12, 'rgba(255,200,120,0.55)'], [0.4, 'rgba(255,140,60,0.16)'], [1, 'rgba(255,100,40,0)']]); this.extraTex.push(tex);
      const mat = new THREE.MeshBasicMaterial({ map: tex, color: new THREE.Color(h.color ?? 0xffffff).multiplyScalar(h.i ?? 1), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, opacity: 1 });
      const mesh = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), mat); mesh.scale.set(h.size, h.size, 1); mesh.position.set(h.x ?? 0, h.y ?? 0, h.z ?? 0); mesh.frustumCulled = false; mesh.renderOrder = 4; group.add(mesh);
      const rec = { mesh, mat, cfg: h, rays: null }; this.halos.push(rec);
      if (h.rays) {
        const rt = raysTexture(256, h.rays, h.raysCol); this.extraTex.push(rt);
        const rm = new THREE.MeshBasicMaterial({ map: rt, color: new THREE.Color(h.raysColor ?? h.color ?? 0xffffff).multiplyScalar(h.raysI ?? 0.6), transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, opacity: 1 });
        const rmesh = new THREE.Mesh(new THREE.PlaneGeometry(1, 1), rm); rmesh.scale.set(h.size * (h.raysScale ?? 0.8), h.size * (h.raysScale ?? 0.8), 1); rmesh.position.copy(mesh.position); rmesh.frustumCulled = false; rmesh.renderOrder = 4; group.add(rmesh); rec.rays = { mesh: rmesh, mat: rm };
      }
    }
    // ---- background galaxies (T5): two InstancedMeshes (2 draw calls) of quads with a procedural spiral atlas (tile 0: three-arm spiral, tile 1: barred two-arm) ----
    const G = S.galaxies; if (G) {
      const n = low ? Math.ceil(G.n * 0.6) : G.n, geo = new THREE.PlaneGeometry(1, 1), M = new THREE.Matrix4(), Q = new THREE.Quaternion(), Pv = new THREE.Vector3(), Sc = new THREE.Vector3(), Z = new THREE.Vector3(0, 0, 1), Dv = new THREE.Vector3(), Qr = new THREE.Quaternion(), c = new THREE.Color();
      { const p = geo.attributes.position, nn = geo.attributes.normal, col = new Float32Array(p.count * 3); for (let i = 0; i < p.count; i++) { nn.setXYZ(i, p.getX(i) * 2, p.getY(i) * 2, -1); col[i * 3] = GS.galaxy; col[i * 3 + 1] = 2; } geo.setAttribute('color', new THREE.BufferAttribute(col, 3)); }
      const im = new THREE.InstancedMesh(geo, gasMat(), n); im.frustumCulled = false; im.renderOrder = -6; im.name = 'bgGalaxies';
      for (let i = 0; i < n; i++) {
        const v = rng.range(-0.5, 0.92), th = rng.range(0, TAU), rr = Math.sqrt(1 - v * v); Dv.set(Math.cos(th) * rr, v, Math.sin(th) * rr);
        Pv.copy(Dv).multiplyScalar(G.r); Q.setFromUnitVectors(Z, Dv.clone().negate()); Qr.setFromAxisAngle(Z, rng.range(0, TAU)); Q.multiply(Qr);
        const s2 = G.size * (0.12 + 0.9 * Math.pow(rng.next(), 3.5)); Sc.set(s2, s2 * rng.range(0.22, 1), s2); M.compose(Pv, Q, Sc); im.setMatrixAt(i, M);
        c.setHSL(rng.next() < 0.5 ? rng.range(0.55, 0.64) : rng.range(0.06, 0.12), rng.range(0.1, 0.35), rng.range(0.2, 0.6)); im.setColorAt(i, c);
      }
      im.instanceMatrix.needsUpdate = true; im.instanceColor.needsUpdate = true; group.add(im); this.follow.push({ obj: im, k: 1 });
    }
    // ---- the front of a solar storm or a supernova (late_play.js moves it): a wall of thin fire, one draw call, hidden until there is one
    { const g = new THREE.CylinderGeometry(1, 1, 2, low ? 64 : 128, 1, true), m = new THREE.ShaderMaterial({ name: 'spaceFront', uniforms: { uA: { value: 0 }, uTime: SPU.uTime, uN3: { value: noise3() } }, vertexShader: 'varying vec3 vP; varying vec2 vU; void main(){ vP=position; vU=uv; gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.); }',
        fragmentShader: `varying vec3 vP; varying vec2 vU; uniform float uA,uTime; ${N3_GLSL} void main(){ float h=abs(vP.y); vec4 a=n4(vec3(vP.xz*17.,uTime*.55+vP.y*.8)), b=n4(vec3(vP.xz*43.,uTime*1.2-vP.y*1.6)); float edge=.22+.75*a.r, f=smoothstep(edge,edge*.25,h)*(.35+.9*b.g), c=exp(-h*h*90.); gl_FragColor=vec4((mix(vec3(1.,.30,.10),vec3(.55,.62,1.),a.g*.8)*f*.55+vec3(1.,.86,.66)*c*(.35+.9*b.r))*uA,1.); }`,
        transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending });
      this.front = new THREE.Mesh(g, m); this.front.frustumCulled = false; this.front.visible = false; this.front.renderOrder = 4; this.front.name = 'spaceFront'; group.add(this.front); }
    if (S.build) S.build(this, group, rng);   // tier-specific decor hook
  }
  textures() { const a = super.textures(); for (const t of this.extraTex) a.push(t); return a; }

  setLateSky() { super.setLateSky(false); }   /* rings, air and the dust sheet blend over the sky: it has to be there first */
  // ---------- per frame ----------
  /** the star that lights the bodies (spacemat.js), in this world's numbers; in the cosmos the old Sun, where the solar system became a speck */
  pushSun(time, L) { SPU.uHero.value = this.heroR || 0; const A = this.sp.sunAt, s = this.site; if (A) SPU.uSun.value.set(A.x, A.y, A.z); else if (s) SPU.uSun.value.set(s.x, 17.5 * 1.4 / 30, s.z); else SPU.uSun.value.set(0, 60, 0); SPU.uTime.value = time; if (L) SPU.uCam.value.copy(L); }
  attach(scene) { super.attach(scene); this.pushSun(SPU.uTime.value); }
  /** the headlamp direction for a camera (out: unit vector towards the light) */
  headlamp(camera, out) {
    camera.getWorldDirection(_fw); const fx = _fw.x, fz = _fw.z, il = 1 / (Math.hypot(fx, fz) || 1), cE = Math.cos(this.keyElev), sE = Math.sin(this.keyElev), sd = this.keySide;
    return out.set((-fx * il + fz * il * sd) * cE, sE, (-fz * il - fx * il * sd) * cE).normalize();
  }
  /** after a seam the camera-following decor (star points, dust, halos, rim light, reflections) eases in instead of popping: a = 0 right after the swap */
  setDecor(a) {
    this.decorA = a; const e = a * a * (3 - 2 * a);
    for (const f of this.follow) { const m = f.obj.material; if (m) { if (m.userData.o0 === undefined) m.userData.o0 = m.opacity; m.opacity = m.userData.o0 * e; f.obj.visible = e > 0.004; } }
    if (this.rim) { if (this.rimI0 === undefined) this.rimI0 = this.rim.intensity; this.rim.intensity = this.rimI0 * e; }
    if (this.scene && this.env0 !== undefined) this.scene.environmentIntensity = lerp(this.env0, this.mood.env ?? 1, e);
  }
  update(dt, time, camera, focus, focusR) {
    this.heroR = focusR; const S = this.sp, su = this.skyMat.uniforms; su.uTime.value = time; this.sky.position.copy(camera.position);
    if (this.decorA !== undefined && this.decorA < 1) this.setDecor(Math.min(1, this.decorA + dt / 4));
    // headlamp key light: behind-left-above the camera, so lit faces always point at the viewer (a consistent read in every direction)
    camera.getWorldDirection(_fw); const fx = _fw.x, fz = _fw.z, il = 1 / (Math.hypot(fx, fz) || 1), cE = Math.cos(this.keyElev), sE = Math.sin(this.keyElev), sd = this.keySide;
    // behind = -forward ; left = (fz, -fx) rotated; (xz-plane, camera looking along (fx, fz))
    const bx = -fx * il, bz = -fz * il, lx = fz * il, lz = -fx * il;
    this.sunDir.set((bx + lx * sd) * cE, sE, (bz + lz * sd) * cE).normalize();
    const L = this.sunDir; this.sun.target.position.set(focus.x, focus.y, focus.z); this.sun.position.set(focus.x + L.x * 100, focus.y + L.y * 100, focus.z + L.z * 100); this.sun.target.updateMatrixWorld();
    this.pushSun(time, L);
    if (this.rim && S.rim.at) { const A = S.rim.at, dx = A.x - focus.x, dy = Math.max(A.y - focus.y, 0.22 * Math.hypot(A.x - focus.x, A.z - focus.z)), dz = A.z - focus.z, q = 100 / (Math.hypot(dx, dy, dz) || 1); this.rim.target.position.set(focus.x, focus.y, focus.z); this.rim.position.set(focus.x + dx * q, focus.y + dy * q, focus.z + dz * q); this.rim.target.updateMatrixWorld(); }   /* the Sun itself lights the ships and the monster */
    else if (this.rim) { const re = this.rimElev, cR = Math.cos(re), sR = Math.sin(re), rs = this.rimSide; this.rim.target.position.set(focus.x, focus.y, focus.z); this.rim.position.set(focus.x + (-bx * 0.8 + lx * rs) * cR * 100, focus.y + sR * 100, focus.z + (-bz * 0.8 + lz * rs) * cR * 100); this.rim.target.updateMatrixWorld(); }
    // follow groups (star shells: k < 1 lags behind the camera = parallax)
    const cp = camera.position; for (const f of this.follow) f.obj.position.set(cp.x * f.k, cp.y * f.k, cp.z * f.k);
    // dust motes
    for (const ly of this.layers) this.updateLayer(ly, focus, focusR);
    // the sky's sun glow follows the star (T4: the Sun at the centre), gated by its entity being alive
    if (S.sunAt) { const A = S.sunAt, k = KINDS[A.kind], b = k && k.batch; this.aimSkySun(camera, A.x, A.y, A.z, (b && b.list.length ? 1 : 0) * (S.sky.sunAmt ?? 0.5) * (this.sunAmtK ?? 1)); }
    // halos: face the camera, distance fade, optional entity-alive gate
    for (const h of this.halos) this.updateHalo(h, camera, time);
    if (S.tick) S.tick(this, dt, time, camera, focus, focusR);
    // the floor of the world before this one (a disc lying on this floor): gone once the hero has outgrown it
    const F = this.oldFloor; if (F) { const o = 1 - smoothstep(F.R0, F.R1, focusR); F.mat.opacity = o; if (o <= 0.004) { this.oldFloor = null; F.group.traverse((q) => { if (q.geometry) q.geometry.dispose(); }); F.mat.dispose(); if (F.group.parent) F.group.parent.remove(F.group); } }
  }
  updateLayer(ly, focus, R) {
    const a = smoothstep(ly.a0, ly.a1, R) * (1 - smoothstep(ly.b0, ly.b1, R)) * ly.gain * (this.decorA ?? 1) * (this.dustK ?? 1);
    if (a < 0.01) { if (ly.p.visible) ly.p.visible = false; return; }
    ly.p.visible = true; ly.m.opacity = a; const B = ly.B, B2 = 2 * B, off = ly.off, pos = ly.pos, col = ly.col, c0 = ly.col0, n = ly.n, base = ly.base, fx = focus.x, fz = focus.z, hm = ly.hmax * B;
    for (let i = 0; i < n; i++) {
      const i3 = i * 3; let dx = off[i3] * B2 - fx, dz = off[i3 + 2] * B2 - fz; dx -= B2 * Math.floor((dx + B) / B2); dz -= B2 * Math.floor((dz + B) / B2);
      pos[i3] = fx + dx; pos[i3 + 2] = fz + dz; pos[i3 + 1] = 1.2 + off[i3 + 1] * hm;
      const f = (1 - smoothstep(0.55, 1, Math.max(Math.abs(dx), Math.abs(dz)) / B)) * base[i]; col[i3] = c0[i3] * f; col[i3 + 1] = c0[i3 + 1] * f; col[i3 + 2] = c0[i3 + 2] * f;
    }
    const g = ly.p.geometry; g.attributes.position.needsUpdate = true; g.attributes.color.needsUpdate = true;
  }
  updateHalo(h, camera, time) {
    const c = h.cfg, m = h.mesh, cp = camera.position; m.quaternion.copy(camera.quaternion);
    let a = (c.alpha ?? 1) * (this.haloK ?? 1); if (c.kind) { const k = KINDS[c.kind], b = k && k.batch; if (b) a *= b.list.length ? 1 : 0; }   // gated by an entity kind (the Sun is gone once eaten)
    const d = Math.hypot(cp.x - m.position.x, cp.y - m.position.y, cp.z - m.position.z); a *= c.near ? lerp(c.nearMin ?? 0.2, 1, smoothstep(c.near[0], c.near[1], d)) : 1;
    h.a = h.a === undefined ? a : h.a + (a - h.a) * 0.08;   // eased: no pops when the gate flips
    if (h.mat.uniforms) h.mat.uniforms.uA.value = h.a; else h.mat.opacity = h.a; m.visible = h.a > 0.01;
    if (h.rays) { const r = h.rays; r.mesh.visible = m.visible; if (m.visible) { r.mat.opacity = h.a * (0.85 + 0.15 * Math.sin(time * 0.35)); r.mesh.quaternion.copy(camera.quaternion); r.mesh.rotateZ(time * (c.raysSpin ?? 0.015)); } }
  }
  /** point the sky's sun glow at a world position (T4: the Sun at the centre) */
  aimSkySun(camera, x, y, z, amt) { const u = this.skyMat.uniforms; u.uSunDir.value.set(x - camera.position.x, y - camera.position.y, z - camera.position.z).normalize(); if (amt !== undefined) u.uSunAmt.value = amt; }
}

/** 2 on high and ultra, 1 below (the same steps as the sea's, SEAQ in js/game.js) */
export const spaceLv = (g) => (g.quality === 'high' || g.quality === 'ultra' ? 2 : 1);
/** the createWorld hook shared by both tiers */
export const makeSpaceWorld = (def) => (g, cfg) => new SpaceWorld(cfg.seed, def, { level: spaceLv(g), mood: cfg.mood, sunAz: undefined, waterSeg: g.Q.waterSeg, terrainLod: g.Q.terrainLod, lowRes: !!g.Q.fpsCap, macroSize: g.Q.fpsCap ? 1024 : 2048 });
