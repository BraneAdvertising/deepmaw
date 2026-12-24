// ---- SEA SPRAY ---- every drop, sheet, puff, foam patch and bubble the sea throws, drawn as ONE instanced mesh of camera-facing quads (foam: quads lying on the water).
// The motion is analytic and runs on the GPU: a particle is written once when it is born (start, velocity, life, size, gravity, drag) and the vertex shader works out
// where it is at uT, so the CPU never loops over live particles. A ring buffer of N slots (phones fewer); a new particle overwrites the oldest.
// Kinds: DROP  drops thrown from a splash: round beads (big ones) or streaks along their speed on screen (small fast ones), gone when they fall back into the sea
//        SHEET a torn sheet or jet of water (the fingers a crown throws, water sheeting off a body): a ragged streak whose shape varies with its seed
//        CROWN a panel of the crown wall: lies in the vertical plane round the splash (not facing the camera), its foot on the water, its top riding up and out with
//              the particle, so panels side by side make one translucent wall with a torn, lobed rim that breaks into holes as it ages
//        MIST  spray that hangs and spreads (soft, broken up by noise); large slow ones are the haze over a big splash
//        FOAM  white lace lying on the surface, spreading and fading (where a splash lands, behind a swimmer)
//        RING  a ring of foam lying on the surface, running outward from a splash and thinning as it goes
//        BUB   a bubble under the water (a bright rim and a glint), rising and wobbling; drawn only while the camera is under the surface; gone at the surface
// Sizes are world units; gravity per particle (callers scale it so a big splash takes longer, as a real big one does). No lights, no textures: the look is all in
// the fragment shader. Water above the surface is drawn lit by the sky (never darker than the haze behind it); the camera-dependent uniforms are set just before the
// mesh is drawn, from the camera that draws it. One program, compiled at world start through warmWater() (Game.warmup).
import { SURF_GLSL } from './shore.js';
import * as THREE from 'three';
import { SEA } from './world.js';
import { BEND, BEND_GLSL } from './bend.js';

export const DROP = 0, MIST = 1, FOAM = 2, BUB = 3, SHEET = 4, CROWN = 5, RING = 6;

const VERT = `attribute vec4 aA, aB, aC, aD;   // aA: start xyz, birth time; aB: velocity xyz, life; aC: size at birth, size at death, gravity, drag; aD: kind, alpha, seed, stretch
uniform float uT, uSea, uUnder, uTime;
${SURF_GLSL}
float onSurf(vec2 p){ if (uSfA.w <= 0.) return 0.; Coast C = coastAt(p); float o = swIn(C.s); o = o > 0. ? o*(0.13 + 1.55*uSfB.w)*swell2(p).x : 0.; if (C.s < 190. && C.w > 0.) o += smoothstep(-0.2, 0.8, C.s)*surfAt(max(C.s, 0.), C.l, C.w).eta; return uSfA.w*o; }   /* SHORE: foam rides the surf (js/shore.js) */
varying vec2 vQ; varying float vA, vK, vS, vU; varying vec3 vW;
${BEND_GLSL}
void main(){
  float age = uT - aA.w, life = aB.w, u = age / max(life, 1e-4);
  vQ = position.xy; vK = aD.x; vS = aD.z; vU = u;
  if (age < 0. || u >= 1.) { gl_Position = vec4(2., 2., 2., 1.); vA = 0.; return; }
  float k = aD.x, dr = aC.w, g = aC.z, ex = exp(-dr*age), e = dr > 1e-4 ? (1. - ex)/dr : age;
  vec3 p = aA.xyz + aB.xyz*e; p.y -= dr > 1e-4 ? g*(age - e)/dr : 0.5*g*age*age;
  vec3 v = aB.xyz*ex; v.y -= dr > 1e-4 ? g*(1. - ex)/dr : g*age;
  float sz = mix(aC.x, aC.y, sqrt(u)), a = aD.y;
  bool isFlat = (k > 1.5 && k < 2.5) || k > 5.5, crown = k > 4.5 && k < 5.5;
  if (k > 2.5 && k < 3.5) { p.x += sin(age*5.3 + aD.z*40.)*sz*0.7; p.z += cos(age*4.7 + aD.z*23.)*sz*0.7; a *= uUnder; if (p.y > uSea - 0.3*sz) a = 0.; }   // bubbles wobble; seen from under the water only; gone at the surface
  else if (isFlat) { p.y = uSea; }                                                                                                                    // foam lies on the water
  else if (crown) { a *= v.y > 0. ? 1. : smoothstep(0., 1.5*sz, p.y - uSea); }                                                                   // the wall sinks back into the sea
  else if (p.y < uSea - 0.6*sz && v.y < 0.) a = 0.;                                                                                               // spray that falls back into the sea is gone
  a *= smoothstep(0., isFlat ? 0.08 : 0.03, u)*(1. - smoothstep(k < 0.5 || k > 3.5 && !isFlat ? 0.55 : 0.4, 1., u));
  vA = a;
  vec4 mv;
  if (isFlat) { float an = aD.z*6.2832; vec2 c = vec2(cos(an), sin(an)), q = position.xy*sz; vec3 w = p + vec3(q.x*c.x - q.y*c.y, 0., q.x*c.y + q.y*c.x); w.y += onSurf(w.xz); vW = w; mv = viewMatrix*vec4(dmBendP(w), 1.); }
  else if (crown) {
    vec2 h = aB.xz; float hl = length(h); vec3 T = hl > 1e-6 ? vec3(-h.y, 0., h.x)/hl : vec3(1., 0., 0.);
    vec3 base = vec3(mix(aA.x, p.x, 0.75), uSea, mix(aA.z, p.z, 0.75)), tip = vec3(p.x, max(p.y, uSea), p.z);   // the foot stays on the water a little inside the rim; the top rides the particle
    float t = position.y*0.5 + 0.5; vec3 w = mix(base, tip, t) + T*position.x*sz*mix(1.0, 0.6, t); vW = w; mv = viewMatrix*vec4(dmBendP(w), 1.);
  }
  else {
    vW = p; mv = viewMatrix*vec4(dmBendP(p), 1.);
    vec2 d = (viewMatrix*vec4(v, 0.)).xy; float L = length(d); vec2 ax = L > 1e-6 ? d/L : vec2(0., 1.), ay = vec2(-ax.y, ax.x);
    float len = sz + aD.w*L;                       // stretched along its speed on screen: a drop reads as a streak, a sheet as a torn ribbon
    mv.xy += ax*position.y*len + ay*position.x*sz;
  }
  gl_Position = projectionMatrix*mv;
}`;
const FRAG = `uniform vec3 uTint, uFogC, uCam; uniform float uFogD, uLight, uT, uUnder, uThin;
varying vec2 vQ; varying float vA, vK, vS, vU; varying vec3 vW;
float h21(vec2 p){ p = fract(p*vec2(123.34, 456.21)); p += dot(p, p + 45.32); return fract(p.x*p.y); }
float vn(vec2 p){ vec2 i = floor(p), f = fract(p); f = f*f*(3. - 2.*f); return mix(mix(h21(i), h21(i + vec2(1., 0.)), f.x), mix(h21(i + vec2(0., 1.)), h21(i + vec2(1., 1.)), f.x), f.y); }
void main(){
  if (vA < 0.004) discard;
  float r = length(vQ), a; vec3 col = uTint;
  if (vK < 0.5) { a = pow(max(0., 1. - r*r), 1.2)*0.92; col *= 1.0 + 0.18*smoothstep(0.7, 0., length(vQ - vec2(-0.25, 0.3))); }                 // DROP: a bead with a bright core
  else if (vK < 1.5) { float n = vn(vQ*2.2 + vS*37.) * 0.6 + vn(vQ*5. - vS*11. + vU*2.)*0.4; a = smoothstep(1., 0.25, r)*(0.35 + 0.65*n); col *= 0.94 + 0.08*n; }   // MIST
  else if (vK < 2.5) { vec2 p = vQ*3.2 + vS*53.; float n = vn(p + vU*1.5)*vn(p*2.3 - vU*2.1 + 4.1); float lace = smoothstep(0.12, 0.34, n + 0.1*vn(p*6.));   // FOAM: lace, thinning out as it ages
    a = lace*smoothstep(1., 0.55 + 0.2*vU, r)*(1. - 0.5*vU); col *= 0.96; }
  else if (vK < 3.5) { float rim = smoothstep(0.62, 0.86, r)*smoothstep(1., 0.9, r), gl = smoothstep(0.32, 0., length(vQ - vec2(-0.32, 0.34))); a = rim*0.85 + gl + 0.07*(1. - r); col = mix(uTint, vec3(1.), gl)*1.1; }   // BUB
  else if (vK < 4.5) { float sh = fract(vS*7.31), y = vQ.y*0.5 + 0.5, yt = mix(y, y*y*(3. - 2.*y), sh);   // SHEET: a torn sheet of water, long along its motion (y: tail 0 .. head 1)
    float n1 = vn(vec2(vQ.x*2.2 + vS*29., y*3. - vU*1.5)), n2 = vn(vQ*vec2(6., 5.) + vS*13. + vU*2.), n3 = vn(vQ*vec2(11., 8.) + vS*5. - vU);
    float w = (0.18 + 0.62*pow(sin(3.1416*yt), 0.6 + 0.8*sh))*(0.7 + 0.6*n1)*(1. - 0.35*vU);                                             // a lens or a teardrop, ragged, narrowing as it breaks up
    a = smoothstep(w, w*0.3, abs(vQ.x + 0.3*(n1 - 0.5)*(1. - y)));                                                                      // feathered torn edges, the tail wandering
    float brk = smoothstep(0.2 + 0.6*vU, 0.6 + 0.5*vU, n2 + 0.55*y);                                                                    // from the tail (and more with age) it breaks into droplets
    a *= mix(smoothstep(0.6, 0.78, n3)*0.9, 1., brk)*(0.3 + 0.45*n1 + 0.25*n2)*smoothstep(1., 0.72, r)*0.85; col *= 0.95 + 0.1*n2; }   // never reaches the quad's border: no straight edge
  else if (vK < 5.5) { float y = vQ.y*0.5 + 0.5, n = vn(vec2(vQ.x*2.5 + vS*31., y*1.4)), st = vn(vec2(vQ.x*9. + vS*13., y*2.5 - vU));          // CROWN: a translucent wall, streaked, a torn bright rim on top
    float edge = 0.8 + 0.18*vn(vec2(vQ.x*3.5 + vS*7., vS*3.)) - 0.1*vU, holes = smoothstep(0.18, 0.4, vn(vQ*vec2(3., 2.4) + vS*17. + vU*1.7) + 0.55 - 0.6*vU);
    a = smoothstep(1., 0.55, abs(vQ.x))*smoothstep(edge + 0.06, edge - 0.05, y)*smoothstep(0., 0.12, y)*(0.22 + 0.3*st + 0.25*smoothstep(edge - 0.3, edge - 0.02, y))*holes*(0.75 + 0.25*n);
    col *= 0.96 + 0.16*smoothstep(edge - 0.3, edge, y); }
  else { vec2 p = vQ*4. + vS*41.; float band = 0.06 + 0.12*(1. - vU), d = abs(r - 0.82 - 0.06*(vn(vec2(atan(vQ.y, vQ.x)*3., vS*9.)) - 0.5)), lace = smoothstep(0.1, 0.32, vn(p + vU)*vn(p*2.1 - vU*1.7 + 3.));   // RING: a ring of foam, thinner as it runs out
    a = smoothstep(band, band*0.3, d)*(0.4 + 0.6*lace)*(1. - 0.55*vU); col *= 0.97; }
  a *= vA; if (a < 0.004) discard;
  float L = length(vW - uCam), f = 1. - exp(-pow(L*uFogD, 2.)); col = mix(col*mix(1., uLight, uUnder), uFogC, f);
  if (uUnder < 0.5) col = max(col, uFogC);   // above the water: lit by the sky, never darker than the haze behind it
  gl_FragColor = vec4(col, a * uThin);   /* LATE: from kilometres up a splash is a thin veil (js/tiers/skydeck.js) */
}`;

let _mat = null, _warm = null, _no = null;
/** the empty table of the surf (no shore in this world) */
export function noSurf() { if (!_no) { _no = new THREE.DataTexture(new Float32Array(4), 1, 1, THREE.RGBAFormat, THREE.FloatType); _no.needsUpdate = true; } return _no; }
/** the spray material (one per page; never disposed, so its program stays compiled) */
export function sprayMat() {
  if (_mat) return _mat;
  _mat = new THREE.ShaderMaterial({ uniforms: { uT: { value: 0 }, uThin: { value: 1 }, uSea: { value: SEA }, uUnder: { value: 0 }, uTint: { value: new THREE.Color(0xeaf6ff) }, uFogC: { value: new THREE.Color(0xbfd6e6) }, uFogD: { value: 0 }, uCam: { value: new THREE.Vector3() }, uLight: { value: 1 }, dmBend: { value: BEND.v }, dmBendM: { value: BEND.m }, uTime: { value: 0 }, uSfT: { value: noSurf() }, uSfW: { value: noSurf() }, uSfC: { value: 1 }, uSfA: { value: new THREE.Vector4(0, 5.6, 60, 0) }, uSfB: { value: new THREE.Vector4(100, 300, 1000, 0) } },
    vertexShader: VERT, fragmentShader: FRAG, transparent: true, depthWrite: false, side: THREE.DoubleSide });
  return _mat;
}
function quadGeo(N) {
  const g = new THREE.InstancedBufferGeometry(); g.setIndex([0, 1, 2, 0, 2, 3]); g.setAttribute('position', new THREE.BufferAttribute(new Float32Array([-1, -1, 0, 1, -1, 0, 1, 1, 0, -1, 1, 0]), 3));
  for (const k of ['aA', 'aB', 'aC', 'aD']) { const at = new THREE.InstancedBufferAttribute(new Float32Array(N * 4), 4); at.setUsage(THREE.DynamicDrawUsage); g.setAttribute(k, at); }
  g.instanceCount = N; g.boundingSphere = new THREE.Sphere(new THREE.Vector3(), 1e9); return g;
}
/** a stand-in for Game.warmup: the spray program is compiled with the world, not on the first splash */
export function warmWater() { if (_warm) return _warm; const m = new THREE.Mesh(quadGeo(1), sprayMat()); m.frustumCulled = false; m.name = 'warmWater'; _warm = new THREE.Group(); _warm.add(m); return _warm; }

export class Spray {
  constructor(N) {
    this.N = N; this.geo = quadGeo(N); this.mat = sprayMat(); this.mesh = new THREE.Mesh(this.geo, this.mat); this.mesh.frustumCulled = false; this.mesh.renderOrder = 4; this.mesh.visible = false; this.mesh.name = 'seaSpray';
    this.A = this.geo.attributes.aA.array; this.B = this.geo.attributes.aB.array; this.C = this.geo.attributes.aC.array; this.D = this.geo.attributes.aD.array;
    for (let i = 0; i < N; i++) { this.A[i * 4 + 3] = -1e9; this.B[i * 4 + 3] = 1; }
    this.head = 0; this.t = 0; this.until = -1; this.lo = N; this.hi = -1; this.wrap = false; this.born = 0; this.queue = []; this.conv = null;
    this.mesh.onBeforeRender = (r, scene, cam) => this.view(scene, cam);
  }
  /** the camera-dependent uniforms, from the camera that draws the spray (a cut-scene or test camera may sit on the other side of the surface from the game's) */
  view(scene, cam) {
    const U = this.mat.uniforms; if (!cam) return; const under = cam.position.y < SEA - 0.01, f = scene && scene.fog; U.uCam.value.copy(cam.position); U.uUnder.value = under ? 1 : 0;
    if (f && f.color) { U.uFogC.value.copy(f.color); U.uFogD.value = f.density || 0; } else U.uFogD.value = 0;
  }
  /** one particle. kind DROP / SHEET / MIST / FOAM / BUB; (x, y, z) start, (vx, vy, vz) velocity, s0 -> s1 half size, life (s), g gravity (units/s^2, negative rises), dr drag (1/s), a alpha, st stretch (s of travel drawn) */
  add(kind, x, y, z, vx, vy, vz, s0, s1, life, g, dr, a, st = 0) {
    const c = this.conv; if (c) { x = x * c.K + c.x; y = y * c.K + c.y; z = z * c.K + c.z; vx *= c.K; vy *= c.K; vz *= c.K; s0 *= c.K; s1 *= c.K; g *= c.K; }
    const i = this.head, j = i * 4; this.head = (i + 1) % this.N; if (this.head === 0) this.wrap = true;
    const A = this.A, B = this.B, C = this.C, D = this.D;
    A[j] = x; A[j + 1] = y; A[j + 2] = z; A[j + 3] = this.t; B[j] = vx; B[j + 1] = vy; B[j + 2] = vz; B[j + 3] = life; C[j] = s0; C[j + 1] = s1; C[j + 2] = g; C[j + 3] = dr; D[j] = kind; D[j + 1] = a; D[j + 2] = Math.random(); D[j + 3] = st;
    if (i < this.lo) this.lo = i; if (i > this.hi) this.hi = i; if (this.t + life > this.until) this.until = this.t + life; this.born++;
    return i;
  }
  /** a call at time t + delay (pops of bubbles at the surface, foam where drops land, the late jet of a splash); bounded */
  later(delay, fn) { if (this.queue.length < 160) this.queue.push({ t: this.t + delay, fn, c: this.conv }); }
  /** ---- ONE WORLD ---- every length becomes K times what it was, then moves: the particles in the air at once; what is still queued was written in the old numbers, so it is converted when it runs (conv) */
  rescale(K, x, y, z) {
    const { A, B, C } = this; for (let i = 0; i < this.N; i++) { const j = i * 4; A[j] = A[j] * K + x; A[j + 1] = A[j + 1] * K + y; A[j + 2] = A[j + 2] * K + z; B[j] *= K; B[j + 1] *= K; B[j + 2] *= K; C[j] *= K; C[j + 1] *= K; C[j + 2] *= K; }
    this.lo = 0; this.hi = this.N - 1; for (const e of this.queue) { const c = e.c; e.c = c ? { K: c.K * K, x: c.x * K + x, y: c.y * K + y, z: c.z * K + z } : { K, x, y, z }; }
  }
  clear() { for (let i = 0; i < this.N; i++) this.A[i * 4 + 3] = -1e9; this.lo = 0; this.hi = this.N - 1; this.until = -1; this.queue.length = 0; this.flush(); this.mesh.visible = false; }
  /** advance the clock, run what is due, upload the slots written this frame */
  update(dt) {
    this.t += dt; const q = this.queue;
    if (q.length) { let k = 0; for (let i = 0; i < q.length; i++) { const e = q[i]; if (e.t <= this.t) { this.conv = e.c || null; try { e.fn(); } catch (err) { /* a stale callback */ } this.conv = null; } else q[k++] = e; } q.length = k; }
    this.mat.uniforms.uT.value = this.t; this.flush(); this.mesh.visible = this.t < this.until;
  }
  flush() {
    if (this.hi < this.lo) return; const at = this.geo.attributes, lo = this.lo, n = this.hi - lo + 1;
    for (const k of ['aA', 'aB', 'aC', 'aD']) { const a = at[k]; a.clearUpdateRanges(); a.addUpdateRange(lo * 4, n * 4); a.needsUpdate = true; }
    this.lo = this.N; this.hi = -1;
  }
  /** live (not yet expired) particles, for tests */
  live() { let n = 0; for (let i = 0; i < this.N; i++) { const j = i * 4; if (this.A[j + 3] > -1e8 && this.t - this.A[j + 3] < this.B[j + 3]) n++; } return n; }
  dispose() { if (this.mesh.parent) this.mesh.parent.remove(this.mesh); this.geo.dispose(); }
}
