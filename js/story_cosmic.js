// DEEPMAW story, ACT VI (chapters 12 SOLAR FEAST and 13 EVENT HORIZON). Imported by js/story.js; everything of the two chapters lives here:
//   * cosmic forms of the kaiju: applyCosmic(monster) patches the monster's own hide / feature materials in place (star-speckled hide, drifting nebula
//     glow, coloured fresnel rim; one palette per species: DEEPMAW, FERROX, GORMAUL, SKRITCH). Programs are compiled at chapter start (warm()).
//   * chapter 12: the Sun cut-scene (the hero pulls the Sun out of the sky and swallows it), the rival cannot outgrow the Sun.
//   * chapter 13: devour 80 % of the universe (js/starform.js: radiance, the trigger, the finale star -> supernova -> black hole -> black), then the credits
//     overlay with a synthesised score and the main menu. The rival can never outgrow the hero far enough to swallow it (RIVAL13).
// Story hooks: Story.begin -> new Cosmic(g, story); Story.tick -> cosmic.tick(dt); Story.onEat -> cosmic.onEat(e); Story.draw -> cosmic.hud(); Story.outro -> cosmic.outro(kind); Story.remove -> cosmic.dispose().
import * as THREE from 'three';
import { KINDS } from './kinds.js';
import { rToMass, massToR } from './util.js';
import { growthM } from './monsterModel.js';
import { SUN_SWELL } from './story_carry.js';
import { CMPF } from './scale.js';
import SPECIES from './species/index.js';
import { STAR_AT } from './starpct.js';
import { albumHtml } from './story_paper.js';   /* the photographs of this story, for the credits */
import { lifeText } from './story_carry.js';

export const PLANETS = ['Mercury', 'Venus', 'Earth', 'Mars', 'Jupiter', 'Saturn', 'Uranus', 'Neptune'];
export const SUN_R = 22;     // the hero must be this big (local R, tier 4) before the Sun can be swallowed (the Sun is 33 m across: normally edible from R 26.4)
export const UNI_R = 32;     // THE UNIVERSE (size 40) is edible from R 32 (no goal depends on it: swallowing it is an early trigger, js/starform.js)
const RIVAL13 = 1.08;        // chapter 13: the rival stays below this multiple of the hero's R (a swallow needs 1.3, 1.12 on a knocked-down hero): it fights and competes for food, it cannot end the finale
const RIVAL_CAP = 24;        // chapter 12: the rival never grows big enough to eat the Sun first
const clamp = (v, a, b) => (v < a ? a : v > b ? b : v), lerp = (a, b, t) => a + (b - a) * t, sstep = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
const lowQ = (g) => g.quality === 'low' || g.quality === 'mobile' || !!(g.Q && g.Q.fpsCap);

/** the rival that is left after chapter 11 (a later chapter may record it in the saved progress as `rival`; GORMAUL otherwise) */
export function lastRival() {
  const ok = (k) => ['gormaul', 'skritch', 'ferrox'].includes(k);
  try { const p = JSON.parse(localStorage.getItem('dm_story') || '{}'); if (ok(p.rival)) return p.rival; const r = localStorage.getItem('dm_story_rival'); return ok(r) ? r : 'gormaul'; } catch (e) { return 'gormaul'; }
}
/** chapter 12 remembers which rival it was, so chapter 13 brings back the same one (Story.save keeps only done / seen in 'dm_story') */
function keepRival(k) { try { if (['gormaul', 'skritch', 'ferrox'].includes(k)) localStorage.setItem('dm_story_rival', k); } catch (e) { /* private mode */ } }

// ================================================================================================ cosmic forms
/** per species: a = hide base (deep space), b / c = the two nebula colours, s = star colour, glow = the glowing parts, sc = nebula scale, st = star cells per model unit */
export const COSMIC = {
  deepmaw: { a: 0x050820, b: 0x1ec8ff, c: 0x9a3cff, s: 0xeafcff, glow: 0x8af0ff, sc: 2.3, st: 7 },
  ferrox: { a: 0x0c0a12, b: 0xff6a2a, c: 0xffcf4a, s: 0xfff4d8, glow: 0xffb24a, sc: 2.0, st: 6 },
  gormaul: { a: 0x14060f, b: 0xff2f72, c: 0xff9a3a, s: 0xffe8f2, glow: 0xff6a8a, sc: 2.1, st: 6.5 },
  skritch: { a: 0x04140d, b: 0x5aff6a, c: 0x6a4aff, s: 0xecffec, glow: 0xa6ff6a, sc: 2.5, st: 7.5 },
};
const CZ_DECL = `uniform vec3 uCosA, uCosB, uCosC, uCosS; uniform float uCosK, uCosSc, uCosSt;
float czH( vec3 p ) { p = fract( p * 0.3183099 + 0.1 ); p *= 17.0; return fract( p.x * p.y * p.z * ( p.x + p.y + p.z ) ); }
float czN( vec3 x ) { vec3 i = floor( x ), f = fract( x ); f = f * f * ( 3.0 - 2.0 * f );
  return mix( mix( mix( czH( i ), czH( i + vec3( 1.0, 0.0, 0.0 ) ), f.x ), mix( czH( i + vec3( 0.0, 1.0, 0.0 ) ), czH( i + vec3( 1.0, 1.0, 0.0 ) ), f.x ), f.y ),
              mix( mix( czH( i + vec3( 0.0, 0.0, 1.0 ) ), czH( i + vec3( 1.0, 0.0, 1.0 ) ), f.x ), mix( czH( i + vec3( 0.0, 1.0, 1.0 ) ), czH( i + vec3( 1.0, 1.0, 1.0 ) ), f.x ), f.y ), f.z ); }
float czF( vec3 p ) { float a = 0.5, s = 0.0; for ( int i = 0; i < 4; i++ ) { s += a * czN( p ); p = p * 2.03 + vec3( 1.7, 9.2, 3.1 ); a *= 0.5; } return s; }
`;
// hide: the base colour sinks into deep space; nebula clouds drift through it; twinkling stars sit in it; the rim glows in the nebula colours
const SKIN_COL = `diffuseColor.rgb = hideC;
 vec3 czP = vOP * uCosSc; float czA = czF( czP + vec3( 0.0, uTime * 0.05, 0.0 ) ), czB = czF( czP * 1.8 + vec3( 5.2, 1.3, 7.7 ) - vec3( uTime * 0.03 ) );
 diffuseColor.rgb = mix( hideC, uCosA * ( 0.7 + 0.6 * hk.r ) * ( 0.8 + 0.4 * hk.b ) * ( 1.0 - 0.6 * wM ), uCosK );`;
const SKIN_EM = `{ float n1 = smoothstep( 0.42, 0.74, czA ), n2 = smoothstep( 0.5, 0.8, czB );
 vec3 ce = uCosB * n1 * 0.8 + uCosC * n2 * 0.75 + ( uCosB + uCosC ) * n1 * n2 * 0.6;
 vec3 sp = vOP * uCosSt, si = floor( sp ), sf = fract( sp ) - 0.5; float sh = czH( si + 0.37 ); vec3 so = vec3( czH( si + 3.1 ), czH( si + 7.3 ), czH( si + 1.9 ) ) - 0.5;
 float sd = length( sf - so * 0.5 ), st = step( 0.62, sh ) * ( smoothstep( 0.2, 0.02, sd ) + 0.35 * smoothstep( 0.42, 0.1, sd ) ) * ( 0.45 + 0.55 * sin( uTime * ( 1.5 + 3.0 * sh ) + sh * 60.0 ) );
 ce += uCosS * st * 4.0;
 float czR = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.0 ); ce += mix( uCosB, uCosC, 0.35 + 0.3 * n2 ) * czR * 0.85;
 totalEmissiveRadiance += ce * uCosK * ( 1.0 - 0.7 * wM ); }
#include <aomap_fragment>`;
const FEAT_COL = 'diffuseColor.rgb = mix( diffuseColor.rgb, diffuseColor.rgb * 0.3 + uCosA * 0.9, uCosK );\n#include <roughnessmap_fragment>';   /* hooked on an include the feature shader keeps (monsterSkin.js featureMaterial), right after its own colour line: the line itself has changed since, and the old hook on its text no longer matched */
const FEAT_EM = `{ float czR = pow( 1.0 - clamp( dot( normal, normalize( vViewPosition ) ), 0.0, 1.0 ), 2.0 ); totalEmissiveRadiance += ( uCosB * 0.6 + uCosC * 0.4 ) * ( 0.08 + czR * 0.9 ) * uCosK; }
#include <aomap_fragment>`;
const rep = (s, a, b) => { if (!s.includes(a)) { console.warn('cosmic skin: shader hook missing', a.slice(0, 30)); return s; } return s.replace(a, b); };
function patch(mat, CU, edit, tag) {
  if (!mat || !mat.isMaterial || (mat.userData && mat.userData.cz)) return; const ob = mat.onBeforeCompile, ok = mat.customProgramCacheKey ? mat.customProgramCacheKey() : '';
  mat.onBeforeCompile = function (sh, r) { if (ob) ob.call(this, sh, r); for (const k in CU) sh.uniforms[k] = CU[k]; sh.fragmentShader = CZ_DECL + edit(sh.fragmentShader); };
  mat.customProgramCacheKey = () => ok + tag; mat.userData.cz = true; mat.needsUpdate = true;
}
/** turn a monster into its cosmic form (in place, idempotent): returns the uniforms (uCosK = 0..1 blends the look in) */
export function applyCosmic(m, k = 1) {
  const M = m && m.model; if (!M || !M.mats) return null; if (M.cosmic) { M.cosmic.uCosK.value = k; return M.cosmic; }
  const key = (m.pal && m.pal.key) || m.palKey || 'deepmaw', C = COSMIC[key] || COSMIC.deepmaw, col = (h) => ({ value: new THREE.Color(h) });
  const CU = { uCosA: col(C.a), uCosB: col(C.b), uCosC: col(C.c), uCosS: col(C.s), uCosK: { value: k }, uCosSc: { value: C.sc }, uCosSt: { value: C.st } };
  patch(M.mats.skin, CU, (s) => rep(rep(rep(s, 'diffuseColor.rgb = hideC;', SKIN_COL), '#include <aomap_fragment>', SKIN_EM), 'totalEmissiveRadiance += uGlowCol * hk.g * uGlowAmt * 0.62', 'totalEmissiveRadiance += mix( uGlowCol, uCosS, 0.5 * uCosK ) * hk.g * uGlowAmt * 0.62 * ( 1.0 - 0.72 * uCosK )'), '-cz2');
  for (const n of ['feat', 'plate']) patch(M.mats[n], CU, (s) => rep(rep(s, '#include <roughnessmap_fragment>', FEAT_COL), '#include <aomap_fragment>', FEAT_EM), '-cz2');
  if (M.mats.glow && M.mats.glow.emissive) M.mats.glow.emissive.set(C.glow);
  if (M.mats.iris && M.mats.iris.color) M.mats.iris.color.set(C.s);
  if (M.kz && M.kz.cosmic) M.kz.cosmic(CU, C);   /* KAIJU: the GLB model's materials take the same look (js/kaijuCosmic.js) */
  M.cosmic = CU; return CU;
}

// ================================================================================================ scene fx (updated on real time from the shots, always disposed)
let DOT = null;
function dotTex() {
  if (DOT) return DOT; const c = document.createElement('canvas'); c.width = c.height = 64; const x = c.getContext('2d'), gr = x.createRadialGradient(32, 32, 0, 32, 32, 32);
  gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(0.25, 'rgba(255,255,255,.85)'); gr.addColorStop(0.6, 'rgba(255,255,255,.18)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); x.fillStyle = gr; x.fillRect(0, 0, 64, 64);
  DOT = new THREE.CanvasTexture(c); DOT.colorSpace = THREE.SRGBColorSpace; return DOT;
}
const onLayer = (o) => { o.layers.enable(1); o.traverse && o.traverse((c) => c.layers.enable(1)); return o; };
/** particles streaming from spawn points into a (moving) target: spawn(s) fills s.sx/sy/sz and s.dur; to() -> {x,y,z}; swirl = turns around the target on the way in */
class Stream {
  constructor(g, n, spawn, to, o = {}) {
    this.g = g; this.n = n; this.K = 7; this.t = 0; this.stopping = false; this.spawnFn = spawn; this.to = to; this.swirl = o.swirl || 0; this.size = o.size || (() => 1); const N = n * this.K;
    this.pos = new Float32Array(N * 3); this.col = new Float32Array(N * 3); this.s = [];
    const geo = (this.geo = new THREE.BufferGeometry()); geo.setAttribute('position', new THREE.BufferAttribute(this.pos, 3)); geo.setAttribute('color', new THREE.BufferAttribute(this.col, 3));
    this.mat = new THREE.PointsMaterial({ size: 1, map: dotTex(), vertexColors: true, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, toneMapped: false, sizeAttenuation: true });
    this.pts = onLayer(new THREE.Points(geo, this.mat)); this.pts.frustumCulled = false; this.pts.renderOrder = 6; g.scene.add(this.pts);
    const pal = o.cols || [[1, 1, 1], [1, 0.85, 0.5], [1, 0.6, 0.3]];
    for (let i = 0; i < n; i++) { this.s.push({ c: pal[i % pal.length], sx: 0, sy: 0, sz: 0, d: 0, dur: 1 }); this.spawn(this.s[i], Math.random() * 1.4); }
  }
  spawn(s, delay) { this.spawnFn(s); s.d = this.t + delay; }
  update(rdt) {
    this.t += rdt; const p = this.to(), K = this.K, sw = this.swirl;
    for (let i = 0; i < this.n; i++) {
      const s = this.s[i]; let u = (this.t - s.d) / s.dur; if (u > 1) { if (!this.stopping) { this.spawn(s, Math.random() * 0.2); u = 0; } else u = 2; }
      for (let k = 0; k < K; k++) {
        const j = (i * K + k) * 3, uk = clamp(u - k * 0.03 * (0.3 + u), 0, 1), e = Math.pow(uk, 2.0), vis = u < 0 || u > 1 ? 0 : clamp(u * 4, 0, 1) * Math.pow(1 - k / K, 1.4) * (k === 0 ? 1.3 : 0.85);
        let dx = (s.sx - p.x) * (1 - e), dz = (s.sz - p.z) * (1 - e); const dy = (s.sy - p.y) * (1 - e);
        if (sw) { const a = sw * e * 6.283, ca = Math.cos(a), sa = Math.sin(a), rx = dx * ca - dz * sa; dz = dx * sa + dz * ca; dx = rx; }
        this.pos[j] = p.x + dx; this.pos[j + 1] = p.y + dy; this.pos[j + 2] = p.z + dz; this.col[j] = s.c[0] * vis; this.col[j + 1] = s.c[1] * vis; this.col[j + 2] = s.c[2] * vis;
      }
    }
    this.geo.attributes.position.needsUpdate = true; this.geo.attributes.color.needsUpdate = true; this.mat.size = this.size();
    return !this.stopping || this.t < this.stopT + 2.5;
  }
  stop() { if (!this.stopping) { this.stopping = true; this.stopT = this.t; } }
  dispose() { this.g.scene.remove(this.pts); this.geo.dispose(); this.mat.dispose(); }
}
// fresnel shell: bright at the silhouette, see-through in the middle (the blast front of the supernova)
const SHELL_V = 'varying vec3 vN; varying vec3 vV; varying vec3 vP; void main(){ vec4 wp = modelMatrix * vec4(position, 1.0); vN = normalize(mat3(modelMatrix) * normal); vV = normalize(cameraPosition - wp.xyz); vP = position; gl_Position = projectionMatrix * viewMatrix * wp; }';
const SHELL_F = 'uniform vec3 uA; uniform vec3 uB; uniform float uOp; uniform float uT; varying vec3 vN; varying vec3 vV; varying vec3 vP; void main(){ float f = 1.0 - abs(dot(normalize(vN), normalize(vV))); float n = 0.6 + 0.4 * sin(vP.x * 9.0 + uT * 2.0) * sin(vP.y * 7.0 - uT * 1.3) * sin(vP.z * 8.0 + uT); float a = (pow(f, 1.8) * 0.9 + 0.08) * uOp * n; gl_FragColor = vec4(mix(uA, uB, f) * a, a); }';
// accretion disc: hot white inside, orange, then red; spiral streaks turning around the hole
const DISC_V = 'varying vec2 vU; void main(){ vU = position.xy; gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }';
const DISC_F = 'uniform float uT; uniform float uOp; varying vec2 vU; void main(){ float r = length(vU), a = atan(vU.y, vU.x); float k = clamp((r - 1.25) / 2.75, 0.0, 1.0); float sw = 0.55 + 0.45 * sin(a * 5.0 - log(r) * 14.0 + uT * 3.0); float fall = (1.0 - k) * (1.0 - k) * smoothstep(1.2, 1.4, r) * smoothstep(4.0, 3.2, r); vec3 c = mix(vec3(1.0, 0.95, 0.85), mix(vec3(1.0, 0.55, 0.18), vec3(0.75, 0.12, 0.25), smoothstep(0.3, 1.0, k)), smoothstep(0.0, 0.35, k)); float A = fall * sw * uOp * 1.6; gl_FragColor = vec4(c * A, A); }';
const shellMat = (a, b) => new THREE.ShaderMaterial({ uniforms: { uA: { value: new THREE.Color(a) }, uB: { value: new THREE.Color(b) }, uOp: { value: 0 }, uT: { value: 0 } }, vertexShader: SHELL_V, fragmentShader: SHELL_F, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false, side: THREE.DoubleSide, fog: false });
const discMat = () => new THREE.ShaderMaterial({ uniforms: { uT: { value: 0 }, uOp: { value: 0 } }, vertexShader: DISC_V, fragmentShader: DISC_F, transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, toneMapped: false, side: THREE.DoubleSide, fog: false });
const spriteMat = (c, o) => new THREE.SpriteMaterial({ map: dotTex(), color: c, transparent: true, opacity: o, blending: THREE.AdditiveBlending, depthWrite: false, fog: false, toneMapped: false });

class Nova {   // the star that was the hero: a white core flare, a fresnel blast shell, a flat shock ring and a slower violet remnant
  constructor(g, at, R) {
    this.g = g; this.at = at; this.R = R; this.t = 0; this.grp = onLayer(new THREE.Group()); this.grp.position.set(at.x, at.y, at.z); g.scene.add(this.grp);
    this.geo = new THREE.SphereGeometry(1, 48, 24); this.rgeo = new THREE.RingGeometry(0.82, 1, 96, 1); this.rgeo.rotateX(-Math.PI / 2);
    this.shell = new THREE.Mesh(this.geo, shellMat(0xffffff, 0x7ab8ff)); this.rem = new THREE.Mesh(this.geo, shellMat(0xff7ad8, 0x6a3cff)); this.ring = new THREE.Mesh(this.rgeo, shellMat(0xfff0d0, 0xffa050));
    this.core = new THREE.Sprite(spriteMat(0xffffff, 1)); this.flare = new THREE.Sprite(spriteMat(0xbcd4ff, 0.8));
    for (const o of [this.shell, this.rem, this.ring, this.core, this.flare]) { o.frustumCulled = false; o.renderOrder = 7; this.grp.add(onLayer(o)); }
  }
  update(rdt) {
    this.t += rdt; const t = this.t, R = this.R, fl = sstep(0, 0.25, t) * (1 - sstep(0.6, 3.2, t));
    this.core.scale.setScalar(R * (2 + 26 * fl)); this.core.material.opacity = fl; this.flare.scale.set(R * (4 + 160 * fl), R * (1 + 5 * fl), 1); this.flare.material.opacity = 0.8 * fl;
    const sR = R * (1.2 + 70 * (1 - Math.exp(-t * 0.9))); this.shell.scale.setScalar(sR); this.shell.material.uniforms.uOp.value = 1.3 * sstep(0, 0.15, t) * (1 - sstep(1.5, 6, t)); this.shell.material.uniforms.uT.value = t;
    const rR = R * (1 + 46 * t); this.ring.scale.setScalar(rR); this.ring.material.uniforms.uOp.value = 1.6 * sstep(0, 0.1, t) * (1 - sstep(0.8, 3.6, t));
    const mR = R * (1 + 22 * (1 - Math.exp(-t * 0.5))); this.rem.scale.setScalar(mR); this.rem.material.uniforms.uOp.value = 0.9 * sstep(0.4, 1.4, t) * (1 - sstep(this.fadeAt || 99, (this.fadeAt || 99) + 1.6, t)); this.rem.material.uniforms.uT.value = t * 0.6; this.rem.rotation.y += rdt * 0.1;
    return true;
  }
  fade() { this.fadeAt = this.t; }
  dispose() { this.g.scene.remove(this.grp); this.geo.dispose(); this.rgeo.dispose(); for (const o of [this.shell, this.rem, this.ring, this.core, this.flare]) o.material.dispose(); }
}
class Hole {   // what is left: a black sphere, a tilted accretion disc, a pale photon glow; grows in, may shrink away (end())
  constructor(g, at, R) {
    this.g = g; this.at = at; this.R = R; this.t = 0; this.k = 0; this.grp = onLayer(new THREE.Group()); this.grp.position.set(at.x, at.y, at.z); g.scene.add(this.grp);
    this.sg = new THREE.SphereGeometry(1, 40, 20); this.dg = new THREE.RingGeometry(1.2, 4.0, 128, 4);
    this.ball = new THREE.Mesh(this.sg, new THREE.MeshBasicMaterial({ color: 0x000000, fog: false })); this.disc = new THREE.Mesh(this.dg, discMat()); this.disc.rotation.x = -Math.PI / 2 + 0.32; this.disc2 = new THREE.Mesh(this.dg, discMat()); this.disc2.rotation.x = 0.2; this.disc2.scale.setScalar(0.6);
    this.glow = new THREE.Sprite(spriteMat(0xcfe0ff, 0.5)); this.glow.renderOrder = 5; this.ball.renderOrder = 8; this.disc.renderOrder = 9; this.disc2.renderOrder = 9;
    for (const o of [this.glow, this.ball, this.disc, this.disc2]) { o.frustumCulled = false; this.grp.add(onLayer(o)); o.material.depthTest = false; }   /* drawn over whatever is there: the floor of the universe cut it in half, and a quasar stood before it */
    this.ball.material.transparent = true;   /* in the same pass as its discs, after everything else */
    this.grp.scale.setScalar(1e-3);
  }
  update(rdt) {
    this.t += rdt; const t = this.t; this.k = this.endT !== undefined ? 1 - sstep(this.endT, this.endT + 2.2, t) : sstep(0, 2.4, t);
    const s = Math.max(1e-3, this.R * this.k * (this.endT !== undefined ? 1 : 1 + 0.15 * Math.sin(t * 0.7))); this.grp.scale.setScalar(s);
    this.disc.material.uniforms.uT.value = t; this.disc.material.uniforms.uOp.value = this.k; this.disc2.material.uniforms.uT.value = t * 1.3; this.disc2.material.uniforms.uOp.value = 0.5 * this.k;
    this.disc.rotation.z += rdt * 0.4; this.glow.scale.setScalar(6.5); this.glow.material.opacity = 0.45 * this.k;
    return true;
  }
  end() { if (this.endT === undefined) this.endT = this.t; }
  dispose() { this.g.scene.remove(this.grp); this.sg.dispose(); this.dg.dispose(); for (const o of [this.glow, this.ball, this.disc, this.disc2]) o.material.dispose(); }
}
class Void {   // the universe is gone: the camera sees only layer 1 (scene fx, the lights) on black
  constructor(g) { this.g = g; this.objs = []; this.on = false; }
  apply() {
    if (this.on) return; this.on = true; const g = this.g, cam = g.camera; this.mask = cam.layers.mask;
    g.scene.traverse((o) => { if (o.isLight) { o.layers.enable(1); this.objs.push(o); } }); cam.layers.set(1);
    try { this.cc = new THREE.Color(); g.renderer.getClearColor(this.cc); this.ca = g.renderer.getClearAlpha(); g.renderer.setClearColor(0x000000, 1); } catch (e) { this.cc = null; }
  }
  dispose() { if (!this.on) return; this.on = false; const g = this.g; for (const o of this.objs) o.layers.disable(1); this.objs = []; g.camera.layers.mask = this.mask; if (this.cc) try { g.renderer.setClearColor(this.cc, this.ca); } catch (e) { /* lost */ } }
}

export { Stream, Nova, Hole, Void, dotTex, droneSfx, novaSfx };   /* the star ending (js/starform.js) builds its finale from these */
// ================================================================================================ sound (synthesised)
const au = (g) => { const a = g.audio; return a && a.ctx && !a.muted && a.sfxBus ? a : null; };
function sfx(g, name, vol = 1) { const a = g.audio; try { if (a && (!a.has || a.has(name))) a.play(name, null, null, vol); } catch (e) { /* no sound */ } }
/** a long sub-bass swell with a rising whine and a roaring noise sweep: the star collapsing / the hole drinking (dur seconds) */
function droneSfx(g, dur, up = true) {
  const a = au(g); if (!a) return; const c = a.ctx, t = c.currentTime, o = c.createGain(); o.gain.setValueAtTime(0.0001, t); o.gain.exponentialRampToValueAtTime(0.9, t + 1.2); o.gain.setValueAtTime(0.9, t + dur - 1.4); o.gain.exponentialRampToValueAtTime(0.0001, t + dur); o.connect(a.sfxBus);
  a.os(o, t, dur, { f0: up ? 34 : 60, f1: up ? 62 : 28, g: 0.55, att: 1, hold: dur * 0.6 }); a.os(o, t, dur, { type: 'triangle', f0: up ? 68 : 120, f1: up ? 124 : 55, g: 0.18, att: 1.2, hold: dur * 0.5 });
  a.os(o, t, dur, { type: 'sine', f0: up ? 220 : 880, f1: up ? 880 : 110, g: 0.05, att: dur * 0.5, hold: 0 }); a.nz(o, t, dur, { buf: 'b', type: 'lowpass', f0: up ? 120 : 900, f1: up ? 1400 : 80, q: 0.8, g: 0.35, att: dur * 0.4 });
  setTimeout(() => { try { o.disconnect(); } catch (e) { /* gone */ } }, dur * 1000 + 600);
}
/** the supernova: a huge boom with a bright crack and a long rolling tail (plus the atomic sample if it is loaded) */
function novaSfx(g, P) {
  try { if (g.audio && g.audio.nukeBoom) g.audio.nukeBoom(P.x, P.z, 300); } catch (e) { /* none */ }
  const a = au(g); if (!a) return; const c = a.ctx, t = c.currentTime, o = c.createGain(); o.gain.value = 1; o.connect(a.sfxBus);
  a.os(o, t, 4.5, { f0: 70, f1: 22, tp: 2.4, g: 0.9, att: 0.004 }); a.nz(o, t, 0.12, { type: 'highpass', f0: 2400, f1: 900, q: 0.5, g: 0.9, att: 0.001 }); a.nz(o, t, 5.5, { buf: 'b', f0: 1600, f1: 50, q: 0.6, g: 0.8, att: 0.01 });
  a.nz(o, t + 0.3, 6, { type: 'bandpass', f0: 500, f1: 90, q: 0.6, g: 0.35, att: 0.8 }); if (a.duck) a.duck(0.8, 1.5); setTimeout(() => { try { o.disconnect(); } catch (e) { /* gone */ } }, 7000);
}
/** the credits score: a slow pad (D minor, B flat, G minor, A) of detuned saws under a lowpass, with soft pentatonic bells on top; returns { stop() } */
function creditsMusic(g, len) {
  const a = g.audio; if (!a || !a.ctx || a.muted || !a.musBus) return { stop() {} }; const c = a.ctx, t0 = c.currentTime + 0.05, out = c.createGain(), lp = c.createBiquadFilter();
  out.gain.setValueAtTime(0.0001, t0); out.gain.exponentialRampToValueAtTime(0.42, t0 + 3); lp.type = 'lowpass'; lp.frequency.value = 1100; lp.Q.value = 0.4; lp.connect(out); out.connect(a.musBus);
  const hz = (n) => 440 * Math.pow(2, (n - 69) / 12), CH = [[38, 50, 57, 62, 65], [34, 46, 53, 58, 62], [31, 43, 50, 55, 58], [33, 45, 52, 57, 61]], D = 7.5;
  for (let i = 0; i * D < len; i++) { const ch = CH[i % 4], t = t0 + i * D; for (const n of ch) for (const det of [-7, 7]) a.os(lp, t, D + 2.2, { type: n < 40 ? 'triangle' : 'sawtooth', f0: hz(n), g: n < 40 ? 0.16 : 0.045, att: 2.2, hold: D - 2.4, det }); }
  const pent = [74, 77, 79, 81, 84, 86, 89]; for (let t = 2; t < len - 2; t += 0.7 + Math.random() * 1.1) a.os(out, t0 + t, 3.2, { f0: hz(pent[(Math.random() * pent.length) | 0]), g: 0.05 + Math.random() * 0.04, att: 0.01 });
  return { stop() { try { out.gain.cancelScheduledValues(c.currentTime); out.gain.setTargetAtTime(0.0001, c.currentTime, 0.5); } catch (e) { /* gone */ } setTimeout(() => { try { out.disconnect(); } catch (e) { /* gone */ } }, 3000); } };
}

// ================================================================================================ credits
const CR_CSS = `#dm-credits figure{margin:0 auto 34px;width:min(420px,70vw)}#dm-credits figure img{display:block;width:100%;border:6px solid #e9e1cc;border-bottom-width:9px;box-sizing:border-box;transform:rotate(var(--r,-1deg))}#dm-credits figcaption{margin-top:14px;font:italic 500 15px/1.4 Georgia,'Times New Roman',serif;opacity:.85}#dm-credits{position:fixed;inset:0;z-index:60;background:#000;overflow:hidden;opacity:1;transition:opacity 1.2s;cursor:pointer;font-family:var(--ui,system-ui,sans-serif);color:#e9e2ff}
#dm-credits.out{opacity:0;pointer-events:none}#dm-credits .roll{position:absolute;left:0;right:0;top:100%;text-align:center;will-change:transform}
#dm-credits h1{font:900 clamp(44px,9vw,110px)/1 var(--disp,var(--ui,system-ui));letter-spacing:.14em;color:#f3ecff;text-shadow:0 0 24px rgba(196,173,255,.9),0 0 70px rgba(120,90,255,.7);margin:0 0 10px}
#dm-credits h2{font:800 13px/1 system-ui,sans-serif;letter-spacing:.32em;color:#9a8ad0;margin:64px 0 18px}#dm-credits .who{font:900 clamp(22px,3.4vw,34px)/1.15 var(--disp,var(--ui,system-ui));letter-spacing:.12em;margin-top:16px}
#dm-credits .as{font:600 15px/1.4 system-ui,sans-serif;letter-spacing:.12em;opacity:.75}#dm-credits p{font:600 16px/1.6 system-ui,sans-serif;max-width:640px;margin:8px auto;opacity:.85;padding:0 20px}
#dm-credits .end{font:900 clamp(30px,6vw,64px)/1 var(--disp,var(--ui,system-ui));letter-spacing:.3em;margin-top:120px;color:#fff}#dm-credits .skip{position:absolute;right:16px;bottom:12px;font:800 11px/1 system-ui,sans-serif;letter-spacing:.14em;opacity:.45;text-transform:uppercase}`;
/** roll the credits over black (len seconds); resolves when they end or are skipped (any key / click after 1.5 s) */
export function rollCredits(g, len = 0) {
  const album = albumHtml(), C = g.story && g.story.carry, r = C && (C.rec || C.C); len = len || 38 + (album ? 3.2 * album.n : 0);
  return new Promise((resolve) => {
    if (typeof document === 'undefined') return resolve('none');
    if (!document.getElementById('dm-credits-css')) { const s = document.createElement('style'); s.id = 'dm-credits-css'; s.textContent = CR_CSS; document.head.appendChild(s); }
    let el = document.getElementById('dm-credits'); if (el) el.remove(); el = document.createElement('div'); el.id = 'dm-credits';
    const sp = (k) => { const s = SPECIES[k]; return `<div class="who" style="color:${s.ui}">${s.name}</div><div class="as">${s.title}</div>`; };
    el.innerHTML = `<div class="roll"><h1>DEEPMAW</h1><div class="as">a story in thirteen bites</div>
<h2>STARRING</h2>${sp('deepmaw')}<h2>WITH</h2>${sp('ferrox')}${sp('gormaul')}${sp('skritch')}
<h2>ALSO APPEARING (EATEN)</h2><p>crabs, jellyfish and one brave gull · the dogs of the boardwalk · the night shift of the city police · St. Mercy hospital · the army, the cordon and Fort Calder · the harbor</p><p>the islands · the seas · the continents · the Earth · eight planets and their moons · the Sun · every star, nebula and galaxy · the universe</p>
${album ? `<h2>FROM THE FILES OF THE HARBOR HERALD</h2>${album.html}` : ''}
${r && r.eaten ? `<h2>THIS LIFE</h2><p>${lifeText(r)}</p><p>from 23 centimeters to everything there was</p>` : ''}
<h2>MADE WITH</h2><p>three.js, and the patience of one small city</p><h2>THANK YOU FOR PLAYING</h2><div class="end">THE END</div><p style="margin-top:28px;opacity:.6">...or the first light of the next one.</p><div style="height:45vh"></div></div><div class="skip">${g.touchMode ? 'tap' : 'press any key'} to skip</div>`;
    document.body.appendChild(el); const roll = el.querySelector('.roll'), music = creditsMusic(g, len + 4), t0 = performance.now(); let done = false, raf = 0;
    const fin = (why) => { if (done) return; done = true; cancelAnimationFrame(raf); clearTimeout(to); window.removeEventListener('keydown', key, true); el.removeEventListener('pointerdown', key); music.stop(); resolve(why); };
    const key = () => { if (performance.now() - t0 > 1500) fin('skip'); };
    const step = () => { if (done) return; const u = Math.min(1, (performance.now() - t0) / (len * 1000)), H = roll.offsetHeight + window.innerHeight; roll.style.transform = `translateY(${-u * H}px)`; if (u >= 1) return fin('done'); raf = requestAnimationFrame(step); };
    const to = setTimeout(() => fin('done'), (len + 2) * 1000);   // also ends when no frames are drawn (hidden tab, headless)
    window.addEventListener('keydown', key, true); el.addEventListener('pointerdown', key); raf = requestAnimationFrame(step);
  });
}
/** after the credits: the end screen is up for a moment under the black overlay; go straight on to the main menu, then lift the overlay */
function creditsToMenu(g) {
  const el = typeof document !== 'undefined' && document.getElementById('dm-credits'); let n = 0;
  const go = () => { const b = document.getElementById('e-menu'); if (g.state === 'end' && b) { b.click(); setTimeout(() => { const cv = document.getElementById('dm-credits-cover'); if (cv) cv.remove(); if (el) { el.classList.add('out'); setTimeout(() => el.remove(), 1400); } }, 600); return; } if (++n < 80) setTimeout(go, 50); else { if (el) el.remove(); const cv = document.getElementById('dm-credits-cover'); if (cv) cv.remove(); } };
  setTimeout(go, 30);
}

// ================================================================================================ the chapters
/** the share of the universe eaten, in percent, with as many digits as it takes to see it move: it read 0% for the first four minutes of the last chapter, however much was eaten */
const share = (v) => (v <= 0 ? '0%' : v >= 10 ? Math.floor(v + 1e-6) + '%' : v >= 1 ? v.toFixed(1) + '%' : v.toFixed(Math.min(7, 1 - Math.floor(Math.log10(v)))) + '%');
export class Cosmic {
  constructor(g, story) {
    this.g = g; this.st = story; this.ch = story.ch.id; this.t = 0; this.fx = []; this.sunDone = false; this.sunCine = false; this.rivalEaten = false; this.uniEaten = false; this.planets = 0; if (g.cfg.cp && story.got.rival) this.rivalEaten = true;   /* CHECKPOINT */
    const P = g.player; this.rival = g.monsters.find((m) => m !== P) || null; if (this.ch === 'solar' && this.rival) keepRival(this.rival.palKey || (this.rival.pal && this.rival.pal.key));
    if (this.ch === 'horizon' && P) {   // the hero has the Sun inside it: it starts the cosmos bigger than its rival
      if (this.rival) { this.setR(this.rival, P.R / 1.35); this.rival.startMass = this.rival.mass; }   /* the hero's size is the one the Sun left it with (js/story_carry.js); the rival, held under the Sun's size in chapter 12, is small enough to be swallowed */
    }
    CMPF.sun = this.ch === 'solar';
    for (const m of g.monsters) applyCosmic(m, 1);
    this.warm();
  }
  setR(m, R) { const ms = rToMass(R); m.mass = m.massTarget = ms; m.R = massToR(ms); m.peakR = Math.max(m.peakR || 0, m.R); if (m.anim) m.anim.R = m.R; if (m.updateMouth) m.updateMouth(); if (m.applyTransform) m.applyTransform(); }
  /** THE WARM GROUP: one hidden object for every material the cosmic scene fx draw with (Stream, Nova, Hole; more through Cosmic.warmers), kept in the scene for the whole chapter.
   *  A hidden object is never drawn, but renderer.compile / compileAsync take it, so its program is compiled with the scene's. The materials are kept alive until unwarm(): three gives a program back when
   *  the last material using it is disposed, and the first real use would then compile it again in the middle of a scene.
   *  prewarm(g, on) is called by Game.warmup (through Story.prewarm) behind the loading screen, when the monsters exist and nothing is compiled yet: the monsters take their cosmic hides and the group joins
   *  the scene, so the warm-up compile that follows builds all of it for the render target the game draws into. on = false (any other game) only clears a group left from the last chapter. */
  static prewarm(g, on = true) {
    Cosmic.unwarm(g); if (!on || !g || !g.scene || typeof document === 'undefined') return null;
    // beginEntrances uses the full tier form. Build its limbs and features now so the first pose reuses the warmed geometry.
    for (const m of g.monsters || []) {
      if (m.model?.setM && m.formR) m.model.setM(growthM(m.formR()));
      applyCosmic(m, 1);
    }
    const grp = new THREE.Group(), geo = new THREE.SphereGeometry(1, 8, 6), pg = new THREE.BufferGeometry(); grp.name = 'cosmic-warm'; grp.visible = false;
    pg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(3), 3)); pg.setAttribute('color', new THREE.BufferAttribute(new Float32Array(3), 3));
    const w = { grp, geo, pg, mats: [], firstProgram: g.renderer?.info.programs.length || 0 }; g.scene.add(grp); g._czWarm = w;
    Cosmic.warmAdd(g, [shellMat(0xffffff, 0xffffff), discMat(), new THREE.MeshBasicMaterial({ color: 0x000000, fog: false }), spriteMat(0xffffff, 1),
      new THREE.PointsMaterial({ size: 1, map: dotTex(), vertexColors: true, transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false, toneMapped: false, sizeAttenuation: true })]);
    for (const f of Cosmic.warmers) { try { Cosmic.warmAdd(g, f(g) || []); } catch (e) { console.error('cosmic warmer', e); } }
    return w;
  }
  /** r170's compileAsync waits for links, but the first draw still queries uniforms and attributes, uploads geometry and textures,
   *  and builds native pipelines. Do that here without ticking the entrance, camera, sound or clock. */
  static async warmDraw(g) {
    const r = g.renderer, w = g._czWarm;
    if (!w || !g.composer || g.ctxLost) return;
    // Without KHR_parallel_shader_compile, r170 resolves after one timer tick, even with links queued.
    if (!r.extensions.has('KHR_parallel_shader_compile') && !(await Cosmic.waitForGPU(r))) return;
    if (g.ctxLost || g._czWarm !== w) return;
    // Resolve the linked programs together. A synchronous program query between draws can wait for all preceding GPU work.
    await g.runSliced((function* () {
      for (const p of r.info.programs.slice(w.firstProgram)) {
        if (p.program) p.getUniforms?.();   // r170 populates both caches on the first call
        yield;
      }
    })());

    // Use the scene target's formats and MSAA. Aim a small viewport at the hero while the game camera still faces the old world.
    if (g.ctxLost || g._czWarm !== w) return;
    const rt = g.composer.readBuffer, prev = r.getRenderTarget(), viewport = rt.viewport.clone(), views = [], dust = [], uncull = [];
    try {
      // Entity views start empty until the first cull. A single instance warms each batch without drawing the entire universe.
      for (const o of g.grp.children) if (o.isInstancedMesh && !o.visible && o.count === 0) {
        views.push(o); o.visible = true; o.count = 1;
      }
      for (const { p } of g.world.layers) if (!p.visible) { dust.push(p); p.visible = true; }
      // The entrance can emit smoke on its first step. Upload the hidden puff buffers with the star dust.
      const draw = g.fx?.draw;
      if (draw) for (const p of [draw.small, draw.vol]) if (!p.visible) { dust.push(p); p.visible = true; }
      g.scene.traverseVisible((o) => { if (o.geometry && o.frustumCulled) { uncull.push(o); o.frustumCulled = false; } });
      const { x, y, z, R, yaw } = g.player, cam = new THREE.PerspectiveCamera(46, 1, 0.05, 40000);
      cam.position.set(x + 5 * R * Math.sin(yaw + 0.9), y + 2 * R, z + 5 * R * Math.cos(yaw + 0.9));
      cam.lookAt(x, y + R, z);
      rt.viewport.set(0, 0, 64, 64);
      r.setRenderTarget(rt);
      r.render(g.scene, cam);
    } finally {
      for (const o of views) { o.visible = false; o.count = 0; }
      for (const p of dust) p.visible = false;
      for (const o of uncull) o.frustumCulled = true;
      rt.viewport.copy(viewport);
      r.setRenderTarget(prev);
    }

    await Cosmic.waitForGPU(r);
  }
  /** Only a signaled fence makes it safe to proceed with synchronous program queries. */
  static async waitForGPU(r) {
    const gl = r.getContext(), fence = gl.fenceSync(gl.SYNC_GPU_COMMANDS_COMPLETE, 0);
    if (!fence) return false;
    try {
      gl.flush();
      const limit = performance.now() + 8000;
      while (!gl.isContextLost() && performance.now() < limit) {
        const status = gl.clientWaitSync(fence, 0, 0);
        if (status !== gl.TIMEOUT_EXPIRED) return status === gl.ALREADY_SIGNALED || status === gl.CONDITION_SATISFIED;
        await new Promise(resolve => setTimeout(resolve, 8));
      }
      return false;
    } finally { gl.deleteSync(fence); }
  }
  /** put materials (or ready-made objects: a mesh with its own geometry, an instanced mesh...) into the warm group; the group owns them from here on and disposes the materials in unwarm(). Returns the objects added. */
  static warmAdd(g, list) {
    const w = g && g._czWarm, out = []; if (!w) return out;
    for (const x of list) { if (!x) continue; const o = x.isObject3D ? x : x.isSpriteMaterial ? new THREE.Sprite(x) : x.isPointsMaterial ? new THREE.Points(w.pg, x) : new THREE.Mesh(w.geo, x); o.frustumCulled = false; w.grp.add(o); out.push(o);
      o.traverse((c) => { for (const m of c.material ? (Array.isArray(c.material) ? c.material : [c.material]) : []) if (!w.mats.includes(m)) w.mats.push(m); }); }
    return out;
  }
  static unwarm(g) { const w = g && g._czWarm; if (!w) return; g._czWarm = null; try { if (w.grp.parent) w.grp.parent.remove(w.grp); w.geo.dispose(); w.pg.dispose(); for (const m of w.mats) m.dispose(); } catch (e) { console.error('cosmic unwarm', e); } }
  /** the scene-fx programs are compiled before the chapter plays. Normally there is nothing to do here: Game.warmup has compiled the warm group behind the loading screen (prewarm above).
   *  Called with no group (a Cosmic made without a build) it makes the group; called with `extra` (materials or objects, see warmAdd) it adds them. Either way only what is NEW is compiled, now and synchronously:
   *  the new objects alone (never the whole scene), against the live scene's lights and fog, with the composer's render target set. The render target decides tone mapping and output colour space, so a
   *  program compiled for the canvas is a different program from the one the game uses and is never used. */
  warm(extra) {
    const g = this.g; if (!g.renderer || !g.scene || !g.camera || typeof document === 'undefined') return;
    let fresh = null; if (!g._czWarm) { const w = Cosmic.prewarm(g); fresh = w ? w.grp.children.slice().concat((g.monsters || []).map((m) => m.model && m.model.group).filter(Boolean)) : null; }   /* no warm-up ran: the cosmic hides are new too */ if (extra) fresh = (fresh || []).concat(Cosmic.warmAdd(g, Array.isArray(extra) ? extra : [extra]));
    if (!fresh || !fresh.length) return; const r = g.renderer, rt = g.composer && g.composer.readBuffer, prev = r.getRenderTarget();
    try { if (rt) r.setRenderTarget(rt); for (const o of fresh) r.compile(o, g.camera, g.scene); } catch (e) { console.warn('cosmic warm', e); } finally { if (rt) r.setRenderTarget(prev); }
  }
  dispose() { CMPF.sun = false; this.clearFx(); if (this.vd) { this.vd.dispose(); this.vd = null; } Cosmic.unwarm(this.g); }
  addFx(f) { this.fx.push(f); return f; }
  stepFx(rdt) { for (let i = this.fx.length - 1; i >= 0; i--) { let keep = true; try { keep = this.fx[i].update(rdt); } catch (e) { console.error('cosmic fx', e); keep = false; } if (!keep) { try { this.fx[i].dispose(); } catch (e) { /* gone */ } this.fx.splice(i, 1); } } }
  clearFx() { for (const f of this.fx) { try { f.dispose(); } catch (e) { console.error('cosmic fx dispose', e); } } this.fx = []; }
  sun() { const k = KINDS.t4_sun, b = k && k.batch; return b && b.list.find((e) => e.alive && !e.abs) || null; }

  // ---------------------------------------------------------------- goals (called from the CHAPTERS entries in story.js)
  goal(id) {
    const P = this.g.player, rv = this.rival;
    if (id === 'sun') return { ok: this.sunDone, txt: this.sunDone ? '' : P && P.R >= SUN_R ? 'go to it' : 'too small' };
    if (id === 'pct') { const p = this.g.worldPct(), ok = p >= STAR_AT; return { ok, txt: share(Math.min(p, STAR_AT) * 100) }; }   /* reads 80% (and ticks) the moment the finale fires */
    if (id === 'rival') return { ok: this.rivalEaten, txt: this.rivalEaten ? '' : !rv ? '' : P.R >= 1.3 * rv.R ? 'catch it' : rv.R >= 1.3 * P.R ? 'too big' : 'grow' };
    return { ok: false, txt: '' };
  }
  hud() {
    const P = this.g.player, rv = this.rival; if (!P || !rv || !rv.alive || this.rivalEaten) return '';
    const big = rv.R >= 1.3 * P.R, small = P.R >= 1.3 * rv.R, d = Math.hypot(rv.x - P.x, rv.z - P.z) / Math.max(1, P.R);
    return `<div class="g"><i>${big ? '!' : small ? '•' : '·'}</i><span style="font-weight:800;color:${big ? '#b3261e' : small ? '#2f7a2f' : '#23243a'}">${rv.name}${big ? ' is bigger: keep away' : small ? ' is smaller: eat it' : ' is your size'}</span><b>${d < 12 ? 'near' : ''}</b></div>`;
  }
  onEat(e) {
    const k = e && e.k; if (!k) return;
    if (PLANETS.includes(k.name)) this.planets++;
    if (k.name === 'The Sun' && !this.sunCine && !this.sunDone) this.sunScene(null);   // swallowed the ordinary way (a test teleport): still the scene
    if (k.name === 'The Universe') this.uniEaten = true;
  }
  tick(dt) {
    const g = this.g, P = g.player, rv = this.rival; this.t += dt; if (!P) return;
    if (rv && !this.rivalEaten && (rv.swallowed || !rv.alive) && P.alive) this.rivalEaten = true;
    if (this.ch === 'solar') {
      if (rv && rv.alive && rv.R > RIVAL_CAP) { const cap = rToMass(RIVAL_CAP); rv.massTarget = Math.min(rv.massTarget, cap); rv.mass = Math.min(rv.mass, cap); }
      if (!this.sunDone && !this.sunCine && P.alive && P.R >= SUN_R && !(g.cine && g.cine.active)) { const s = this.sun(); if (s) { const d = Math.hypot(s.x - P.x, s.z - P.z); if (d < s.size * 0.5 + 1.6 * P.R) this.sunScene(s); } else this.sunDone = true; }
    }
    if (this.ch === 'horizon') {
      if (rv && rv.alive && P.alive) { const cap = rToMass(RIVAL13 * massToR(Math.min(P.mass, P.massTarget))); /* the hero's mass after this step's hits, not its R from before them */ if (rv.massTarget > cap) rv.massTarget = cap; if (rv.mass > cap) rv.mass = cap; }
      if (!this.burnT && g.star && g.star.k > 0.18 && !g.ended) { this.burnT = true; if (g.hud && g.hud.toast) g.hud.toast('YOU ARE STARTING TO BURN', 'The more of the universe you hold, the brighter you get', 'tier'); }
    }
    if (!(g.cine && g.cine.active)) this.stepFx(dt);
  }

  // ---------------------------------------------------------------- chapter 12: the Sun
  sunScene(sunE) {
    const g = this.g, P = g.player, self = this; if (!g.cine || !P) { this.sunDone = true; return; } this.sunCine = true;
    const k = KINDS.t4_sun, size = (sunE ? sunE.size : k ? k.size : 33), S = sunE ? { x: sunE.x, y: sunE.y + size * 0.0, z: sunE.z, R: size * 0.5 } : { x: P.mouthPos.x, y: P.mouthPos.y, z: P.mouthPos.z, R: P.R };
    const W = g.world, rv = this.rival, freeze = [];
    const mouth = () => P.mouthPos, onSurf = (s) => { const u = Math.random() * 2 - 1, a = Math.random() * 6.283, h = Math.sqrt(1 - u * u), r = S.R * (0.9 + 0.25 * Math.random()); s.sx = S.x + Math.cos(a) * h * r; s.sy = S.y + u * r; s.sz = S.z + Math.sin(a) * h * r; s.dur = 0.9 + Math.random() * 0.8; };
    let sunM = 0; const full = (u) => { if (!sunM) return; const m = rToMass(SUN_SWELL); P.mass = Math.max(P.mass, sunM + (m - sunM) * u); P.massTarget = Math.max(P.massTarget, P.mass); if (u >= 1) { P.mass = P.massTarget = m; P.R = massToR(m); } };   /* it grows in the shot after the gulp */
    let stream = null; const upd = (ctx, u, rdt) => { self.stepFx(rdt); P.eatT = Math.max(P.eatT || 0, 0.8); };
    const swallow = () => {
      const e = sunE && sunE.alive && !sunE.abs ? sunE : self.sun(); if (e) { const m = e.mass; g.ents.beginAbsorb(e, P, 2.4); P.gain(m, e.cat, 1, e); g.eatenMass += m; g.onEat(P, e); }
      sunM = P.mass; P.massTarget = rToMass(SUN_SWELL); /* the Sun swells the hero to the edge of this world: chapter 13 begins at that height */ P.invuln = Math.max(P.invuln || 0, 8);
    };
    const shots = [
      { dur: 3.4, blend: 0.6, ease: 'sine', timeScale: 0.4, cam: { from: { at: 'hero', orbit: [2.5, 2.9, 1.0], look: { at: 'sun' }, fov: 52 }, to: { at: 'hero', orbit: [2.2, 2.3, 0.9], look: { at: 'sun' }, fov: 48 } },
        on: [{ t: 0.1, do: 'caption', text: 'The Sun is just big enough.', dur: 2.6 }, { t: 0.4, do: 'roar', who: 'hero', dur: 2 }, { t: 0.6, do: 'fn', fn: () => { stream = self.addFx(new Stream(g, lowQ(g) ? 90 : 180, onSurf, mouth, { size: () => 0.35 * P.R, cols: [[1, 1, 0.9], [1, 0.8, 0.4], [1, 0.55, 0.2]] })); } }, { t: 1.2, do: 'sfx', name: 'rumble', who: 'hero' }, { t: 1.6, do: 'shake', amt: 0.5 }],
        tick: upd },
      { dur: 3.0, ease: 'sine', timeScale: 0.5, shake: 1, cam: { from: { at: 'hero', orbit: [1.55, 3.6, 1.3], look: { at: 'mid' }, fov: 54 }, to: { at: 'hero', orbit: [1.45, 3.0, 1.1], look: { at: 'mid' }, fov: 50 } },
        on: [{ t: 0.1, do: 'fn', fn: swallow }, { t: 0.1, do: 'sfx', name: 'swallow', who: 'hero' }, { t: 0.2, do: 'shake', amt: 1 }, { t: 2.2, do: 'gulp', who: 'hero', name: 'gulp', dur: 0.8 }, { t: 2.3, do: 'flash', who: 'hero', size: 6, col: 0xfff0c0 }, { t: 2.3, do: 'fade', to: 'white', alpha: 0.85, dur: 0.25 }],
        tick: (ctx, u, rdt) => { upd(ctx, u, rdt); if (W) { W.haloK = 1 - sstep(0.1, 0.8, u); W.sunAmtK = 1 - sstep(0.2, 0.9, u); } } },
      { dur: 4.2, ease: 'sine', timeScale: 0.6, cam: { from: { at: 'hero', orbit: [0.45, 3.4, 1.2], look: { at: 'hero', off: [0, 1.3, 0] }, fov: 48 }, to: { at: 'hero', orbit: [0.75, 5.0, 1.6], look: { at: 'hero', off: [0, 1.5, 0] }, fov: 52 } },
        on: [{ t: 0, do: 'fade', to: 'none', dur: 1.2 }, { t: 0, do: 'fn', fn: () => { if (stream) stream.stop(); } }, { t: 0.3, do: 'ring', who: 'hero', size: 8, col: 0xffc860 }, { t: 0.3, do: 'sfx', name: 'grow', who: 'hero' },
          { t: 0.5, do: 'card', title: 'THE SUN IS EATEN', sub: 'A star burns inside you now.', dur: 2.6, style: 'cosmic' }, { t: 1.4, do: 'roar', who: 'hero', dur: 2.2, shake: 0.5 }],
        tick: (ctx, u, rdt) => { upd(ctx, u, rdt); full(sstep(0.05, 0.9, u)); } },
    ];
    if (rv && rv.alive) shots.push({ dur: 3.4, ease: 'sine', cam: { from: { at: 'rival', orbit: [0.5, 4, 1.4], look: { at: 'rival', off: [0, 1, 0] }, fov: 46 }, to: { at: 'rival', orbit: [0.3, 3.2, 1.2], look: { at: 'rival', off: [0, 1, 0] }, fov: 44 } },
      on: [{ t: 0.2, do: 'caption', text: `In the dark, ${rv.name} looks up. You are big enough for it now.`, dur: 3 }, { t: 0.4, do: 'roar', who: 'rival', dur: 1.6 }], tick: upd });
    const mid = () => ({ x: (P.x + S.x) / 2, y: P.y + P.R, z: (P.z + S.z) / 2, R: P.R });
    const sc = { id: 'story-sun', letterbox: true, skippable: true, skipAfter: 1, shots,
      onStart: () => { P.invuln = Math.max(P.invuln || 0, 30); P.yaw = Math.atan2(S.x - P.x, S.z - P.z); if (rv && rv.alive) { freeze.push([rv, rv.brain]); rv.brain = null; rv.in.x = rv.in.z = 0; rv.invuln = Math.max(rv.invuln || 0, 30); } },
      onEnd: () => { for (const [m, b] of freeze) if (m.brain === null) m.brain = b; P.invuln = 2; if (rv) rv.invuln = 2; if (self.sun() || !sunM) swallow(); full(1); if (W) { W.haloK = 0; W.sunAmtK = 0; } self.clearFx(); self.sunCine = false; self.sunDone = true; CMPF.sun = false; } };
    g.cine.play(sc, { actors: { hero: P, rival: rv, sun: S, mid } });
  }

  // ---------------------------------------------------------------- chapter 13: the star finale (js/starform.js), then the credits
  outro(kind) {
    const g = this.g; if (kind !== 'victory' || this.ch !== 'horizon' || !g.cine || !g.star) return null;
    const sc = g.star.finale({ story: true, cover: () => this.creditsCover() });   /* js/starform.js: star -> supernova -> black hole -> everything falls in -> black */
    return g.cine.play(sc, sc.ctx).then(() => rollCredits(g)).then((why) => { this.creditsDone = why; creditsToMenu(g); return why; });
  }
  /** the black cover the credits roll on (put up before the scene ends, so no frame of the world shows in between) */
  creditsCover() { if (typeof document === 'undefined' || document.getElementById('dm-credits-cover')) return; const d = document.createElement('div'); d.id = 'dm-credits-cover'; d.style.cssText = 'position:fixed;inset:0;z-index:59;background:#000;pointer-events:none'; document.body.appendChild(d); setTimeout(() => d.remove(), 60000); this.cover = d; }
}
/** more materials for the warm group: functions (g) => [material | object, ...] run by Cosmic.prewarm at every cosmic chapter start (a module with its own cosmic fx pushes one here when it loads) */
Cosmic.warmers = [];
